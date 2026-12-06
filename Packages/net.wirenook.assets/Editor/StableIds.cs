using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Wirenook.Assets.Editor
{
    /// <summary>
    /// Numbers the objects inside a generated animator controller by where
    /// they stand in it, so that building the same controller twice writes
    /// the same file.
    ///
    /// Unity gives every object it adds to an asset a random number of its
    /// own (its local file id), and a rebuild adds every state, transition,
    /// clip and tree anew. Left alone, a rebuild that changes nothing
    /// rewrites every line that names one, which is most of them. This
    /// renumbers the saved file: each object's number is a hash of its
    /// place (layer, state, transition by order, behaviour by order, motion
    /// by name), every reference inside the file follows, the objects are
    /// written in the order Unity writes them (by number), and the asset is
    /// imported again from the file.
    ///
    /// Only references within the file change. What points at the
    /// controller from outside points at the controller itself, whose
    /// number is fixed. A reference held in code to one of its parts is
    /// stale afterwards; load it again from the asset.
    /// </summary>
    public static class StableIds
    {
        private const long MainObject = 9100000;

        private static readonly Regex Header = new Regex(@"^--- !u!(\d+) &(-?\d+)(.*)$");
        private static readonly Regex Internal = new Regex(@"\{fileID: (-?\d+)\}");

        /// <summary>Renumbers the controller saved at <paramref name="path"/>. Does nothing if its numbers are already settled.</summary>
        public static void Settle(string path)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null) return;

            var places = Places(controller, path);
            var text = File.ReadAllText(path);
            var renumbered = Renumber(text, places);
            if (renumbered == text) return;
            File.WriteAllText(path, renumbered, new UTF8Encoding(false));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        }

        /// <summary>For each object in the file that the controller reaches, by its present number: a description of its place.</summary>
        private static Dictionary<long, string> Places(AnimatorController controller, string path)
        {
            var places = new Dictionary<long, string>();
            var named = new Dictionary<string, int>();

            void Note(UnityEngine.Object part, string place)
            {
                if (part == null) return;
                if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(part, out string _, out long id)) return;
                if (id == MainObject || places.ContainsKey(id)) return;
                if (AssetDatabase.GetAssetPath(part) != path) return;
                places[id] = place;
            }

            bool Seen(UnityEngine.Object part) =>
                part != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(part, out string _, out long id) && places.ContainsKey(id);

            // Shared motions are named by their names, with a count for a name used twice.
            string ByName(string kind, string name)
            {
                var key = kind + ":" + name;
                named.TryGetValue(key, out var count);
                named[key] = count + 1;
                return count == 0 ? key : key + "#" + count;
            }

            void Motion(Motion motion)
            {
                if (motion == null || Seen(motion) || AssetDatabase.GetAssetPath(motion) != path) return;
                if (motion is BlendTree tree)
                {
                    Note(tree, ByName("Tree", tree.name));
                    foreach (var child in tree.children) Motion(child.motion);
                }
                else
                {
                    Note(motion, ByName(motion.GetType().Name, motion.name));
                }
            }

            void Transitions(IEnumerable<AnimatorTransitionBase> transitions, string place)
            {
                var index = 0;
                foreach (var transition in transitions) Note(transition, place + "/" + index++);
            }

            void Behaviours(IEnumerable<StateMachineBehaviour> behaviours, string place)
            {
                var index = 0;
                foreach (var behaviour in behaviours) Note(behaviour, place + "/B" + index++);
            }

            void Machine(AnimatorStateMachine machine, string place)
            {
                if (machine == null || Seen(machine)) return;
                Note(machine, place);
                foreach (var child in machine.states)
                {
                    var state = child.state;
                    var at = place + "/S:" + state.name;
                    Note(state, at);
                    Transitions(state.transitions, at + "/T");
                    Behaviours(state.behaviours, at);
                    Motion(state.motion);
                }

                Transitions(machine.anyStateTransitions, place + "/Any");
                Transitions(machine.entryTransitions, place + "/Entry");
                Behaviours(machine.behaviours, place);
                foreach (var child in machine.stateMachines)
                {
                    var at = place + "/M:" + child.stateMachine.name;
                    Transitions(machine.GetStateMachineTransitions(child.stateMachine), at + "/Out");
                    Machine(child.stateMachine, at);
                }
            }

            var layers = controller.layers;
            for (var index = 0; index < layers.Length; index++)
            {
                Machine(layers[index].stateMachine, "L" + index + ":" + layers[index].name);
                // A synced layer's own motions.
                foreach (var child in layers[index].stateMachine.states) Motion(layers[index].GetOverrideMotion(child.state));
            }

            // Anything left: clips and trees no state plays, kept in the file all the same.
            foreach (var part in AssetDatabase.LoadAllAssetsAtPath(path).OrderBy(part => part.GetType().Name).ThenBy(part => part.name))
            {
                if (part is Motion motion) Motion(motion);
            }

            return places;
        }

        /// <summary>The file with every object renumbered by its place, and written in order of number.</summary>
        private static string Renumber(string text, Dictionary<long, string> places)
        {
            var newline = text.Contains("\r\n") ? "\r\n" : "\n";
            // The file's last newline belongs to the file, not to whichever object comes last.
            var ended = text.EndsWith(newline, StringComparison.Ordinal);
            var lines = (ended ? text.Substring(0, text.Length - newline.Length) : text).Split(new[] { newline }, StringSplitOptions.None);

            // The preamble, then one document per object.
            var preamble = new List<string>();
            var documents = new List<(long id, string cls, string rest, List<string> body)>();
            foreach (var line in lines)
            {
                var header = Header.Match(line);
                if (header.Success)
                {
                    documents.Add((long.Parse(header.Groups[2].Value), header.Groups[1].Value, header.Groups[3].Value, new List<string>()));
                }
                else if (documents.Count == 0)
                {
                    preamble.Add(line);
                }
                else
                {
                    documents[documents.Count - 1].body.Add(line);
                }
            }

            // An object the controller does not reach keeps its place by what it says, with references blanked.
            string Content(List<string> body) => Internal.Replace(string.Join("\n", body), "{fileID: ?}");

            var taken = new HashSet<long> { MainObject, 0 };
            var numbers = new Dictionary<long, long>();
            var orphans = 0;
            foreach (var document in documents.OrderBy(document => places.ContainsKey(document.id) ? 0 : 1)
                         .ThenBy(document => places.TryGetValue(document.id, out var place) ? place : document.cls + "\n" + Content(document.body),
                             StringComparer.Ordinal))
            {
                if (document.id == MainObject)
                {
                    numbers[document.id] = MainObject;
                    continue;
                }

                var key = places.TryGetValue(document.id, out var known) ? known : "?" + document.cls + "#" + orphans++;
                var number = Hash(key);
                for (var salt = 1; taken.Contains(number); salt++) number = Hash(key + "'" + salt);
                taken.Add(number);
                numbers[document.id] = number;
            }

            string Rewrite(string line) => Internal.Replace(line, match =>
                numbers.TryGetValue(long.Parse(match.Groups[1].Value), out var number) ? "{fileID: " + number + "}" : match.Value);

            var output = new List<string>(preamble);
            foreach (var document in documents.OrderBy(document => numbers[document.id]))
            {
                output.Add("--- !u!" + document.cls + " &" + numbers[document.id] + document.rest);
                output.AddRange(document.body.Select(Rewrite));
            }

            return string.Join(newline, output) + (ended ? newline : "");
        }

        /// <summary>A 64-bit FNV-1a hash of a place: any number but 0 is a valid local file id.</summary>
        private static long Hash(string key)
        {
            unchecked
            {
                var hash = 14695981039346656037UL;
                foreach (var b in Encoding.UTF8.GetBytes(key))
                {
                    hash ^= b;
                    hash *= 1099511628211UL;
                }

                return (long)hash;
            }
        }
    }
}
