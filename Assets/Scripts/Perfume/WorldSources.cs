using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Perfume
{
    /// <summary>Reads a world folder's sources.csv: which files may be used in this project (Phase 5.7).</summary>
    public static class WorldSources
    {
        /// <summary>
        /// The files among <paramref name="files"/> that <paramref name="csv"/> (file, link, author, licence, use) does not cover
        /// with a licence this project accepts: CC0, public domain or own work.
        /// </summary>
        public static List<string> WithoutLicence(IEnumerable<string> files, string csv)
        {
            var accepted = new[] { "cc0", "public domain", "own work" };
            var clear = new HashSet<string>();
            foreach (var line in csv.Split('\n').Skip(1))
            {
                // Quoted fields may hold commas.
                var fields = new List<string> { "" };
                var quoted = false;
                foreach (var c in line.Trim())
                {
                    if (c == '"')
                        quoted = !quoted;
                    else if (c == ',' && !quoted)
                        fields.Add("");
                    else
                        fields[fields.Count - 1] += c;
                }

                if (fields.Count >= 4 && accepted.Any(a => fields[3].Trim().ToLowerInvariant().StartsWith(a)))
                    clear.Add(fields[0].Trim());
            }

            return files.Where(f => !clear.Contains(f) && !clear.Contains(Path.ChangeExtension(f, null))).ToList();
        }
    }
}
