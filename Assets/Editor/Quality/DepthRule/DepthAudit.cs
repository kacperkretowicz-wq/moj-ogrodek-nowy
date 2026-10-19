using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Ember.Quality.DepthRule
{
    public static class DepthAudit
    {
        const string OwnFolder = "Assets/Editor/Quality/DepthRule/";

        // Wyjście generatorów (folder z "/" albo dokładny plik): ręczna edycja i tak znika przy
        // przebudowie, a baseline po fileID nie nadąża za przebudową.
        // W2: każda przebudowa (także w W2FarmGeneratorTests) nadaje wszystkim obiektom nowe fileID;
        //     wartości liczy W2FarmGenerator z DepthRule, a jego kod nadal skanuje DepthCodeScanner.
        // Mapa: scenę pisze Python (Tools/Mapa/unity.py), którego ten skaner nie czyta; order to wiersz
        //     podstawy na zdjęciu (MapaObiekt.Kolejnosc), więc każdy obiekt ma niezerowy order, a dodanie
        //     obiektu przenumerowuje dalsze fileID. Kolejności zapisanej w tej scenie nie sprawdza CI,
        //     tylko narzędzia offline Tools/Mapa. Skrypty Assets/Scripts/Mapa nadal są skanowane.
        static readonly string[] GeneratedYaml =
        {
            "Assets/Scenes/W2/",
            "Assets/Scenes/Mapa/MapaOgrodu.unity"
        };

        public static DepthAuditReport ScanProject(string projectRoot)
        {
            var root = RequireProjectRoot(projectRoot);
            var code = new List<DepthCodeFinding>();
            foreach (var path in CodeFiles(root))
            {
                var relative = RelativePath(root, path);
                if (ShouldSkipCode(relative)) continue;
                code.AddRange(DepthCodeScanner.Scan(relative, File.ReadAllText(path)));
            }

            var yaml = new List<DepthYamlFinding>();
            var assets = Path.Combine(root, "Assets");
            var yamlFiles = Directory.GetFiles(assets, "*", SearchOption.AllDirectories)
                .Where(path =>
                    path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                .OrderBy(path => path, StringComparer.Ordinal);
            foreach (var path in yamlFiles)
            {
                var relative = RelativePath(root, path);
                if (ShouldSkipYaml(relative)) continue;
                yaml.AddRange(DepthYamlScanner.Scan(relative, File.ReadAllText(path)));
            }

            var orderedCode = code
                .OrderBy(finding => finding.path, StringComparer.Ordinal)
                .ThenBy(finding => finding.line)
                .ThenBy(finding => finding.normalizedExpression, StringComparer.Ordinal)
                .ToArray();
            var orderedYaml = yaml
                .OrderBy(finding => finding.path, StringComparer.Ordinal)
                .ThenBy(finding => ParseFileId(finding.fileId))
                .ThenBy(finding => finding.property, StringComparer.Ordinal)
                .ToArray();
            return new DepthAuditReport
            {
                generatedUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                projectRoot = root.Replace('\\', '/'),
                summary = new DepthAuditSummary
                {
                    codeCount = orderedCode.Length,
                    yamlCount = orderedYaml.Length
                },
                codeFindings = orderedCode,
                yamlFindings = orderedYaml
            };
        }

        public static DepthAuditRun Run(
            string projectRoot,
            string outputDirectory,
            string baselinePath)
        {
            if (string.IsNullOrWhiteSpace(outputDirectory))
                throw new DepthAuditInputException("Wymagany katalog wynikowy -drOut");
            if (string.IsNullOrWhiteSpace(baselinePath))
                throw new DepthAuditInputException("Wymagana ścieżka baseline");

            var report = ScanProject(projectRoot);
            var baseline = DepthBaseline.Load(baselinePath);
            var comparison = DepthBaseline.Compare(report, baseline);
            report.baselinePath = Path.GetFullPath(baselinePath).Replace('\\', '/');
            report.summary.newViolationCount = comparison.NewCount;
            Write(outputDirectory, report, comparison);
            return new DepthAuditRun(report, comparison);
        }

        public static void Write(
            string outputDirectory,
            DepthAuditReport report,
            DepthBaselineComparison comparison)
        {
            if (report == null) throw new ArgumentNullException(nameof(report));
            if (comparison == null) throw new ArgumentNullException(nameof(comparison));
            var output = Path.GetFullPath(outputDirectory);
            Directory.CreateDirectory(output);
            File.WriteAllText(
                Path.Combine(output, "depth-audit.json"),
                JsonUtility.ToJson(report, true) + "\n",
                new UTF8Encoding(false));
            File.WriteAllText(
                Path.Combine(output, "raport.md"),
                DepthAuditMarkdown.Build(report, comparison),
                new UTF8Encoding(false));
        }

        public static string RequireProjectRoot(string projectRoot)
        {
            if (string.IsNullOrWhiteSpace(projectRoot))
                throw new DepthAuditInputException("Brak katalogu projektu");
            var root = Path.GetFullPath(projectRoot);
            if (!Directory.Exists(Path.Combine(root, "Assets")))
                throw new DepthAuditInputException(
                    "Katalog projektu nie zawiera Assets: " + root);
            return root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }

        static IEnumerable<string> CodeFiles(string root)
        {
            var roots = new[]
            {
                Path.Combine(root, "Assets", "Scripts"),
                Path.Combine(root, "Assets", "Editor")
            };
            return roots
                .Where(Directory.Exists)
                .SelectMany(path => Directory.GetFiles(path, "*.cs", SearchOption.AllDirectories))
                .OrderBy(path => path, StringComparer.Ordinal);
        }

        static bool ShouldSkipCode(string relativePath)
        {
            var path = relativePath.Replace('\\', '/');
            return path.StartsWith(OwnFolder, StringComparison.Ordinal) ||
                   path.IndexOf("/Tests/", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        static bool ShouldSkipYaml(string relativePath)
        {
            var path = relativePath.Replace('\\', '/');
            return GeneratedYaml.Any(prefix => path.StartsWith(prefix, StringComparison.Ordinal));
        }

        static string RelativePath(string root, string path)
        {
            var rootUri = new Uri(AppendSeparator(Path.GetFullPath(root)));
            var pathUri = new Uri(Path.GetFullPath(path));
            return Uri.UnescapeDataString(rootUri.MakeRelativeUri(pathUri).ToString())
                .Replace('\\', '/');
        }

        static string AppendSeparator(string path)
        {
            return path.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
                ? path
                : path + Path.DirectorySeparatorChar;
        }

        static long ParseFileId(string value)
        {
            long parsed;
            return long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed)
                ? parsed
                : 0;
        }
    }

    public static class DepthBaseline
    {
        public static DepthAuditReport Load(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new DepthAuditInputException("Brak ścieżki baseline");
            if (!File.Exists(path))
                throw new DepthAuditInputException("Brak pliku baseline: " + path);
            try
            {
                return Parse(File.ReadAllText(path), path);
            }
            catch (DepthAuditInputException)
            {
                throw;
            }
            catch (Exception exception)
            {
                throw new DepthAuditInputException(
                    "Nie można odczytać baseline " + path + ": " + exception.Message,
                    exception);
            }
        }

        public static DepthAuditReport Parse(string json, string sourceName = "baseline")
        {
            if (string.IsNullOrWhiteSpace(json))
                throw Invalid(sourceName, "plik jest pusty");
            var text = json.Trim();
            if (text[0] != '{' || text[text.Length - 1] != '}' ||
                text.IndexOf("\"schema\"", StringComparison.Ordinal) < 0 ||
                text.IndexOf("\"codeFindings\"", StringComparison.Ordinal) < 0 ||
                text.IndexOf("\"yamlFindings\"", StringComparison.Ordinal) < 0)
                throw Invalid(sourceName, "brak wymaganych pól");

            DepthAuditReport report;
            try
            {
                report = JsonUtility.FromJson<DepthAuditReport>(text);
            }
            catch (Exception exception)
            {
                throw new DepthAuditInputException(
                    "Nieprawidłowy baseline " + sourceName + ": " + exception.Message,
                    exception);
            }
            if (report == null || report.schema != 1 ||
                report.codeFindings == null || report.yamlFindings == null)
                throw Invalid(sourceName, "oczekiwano schema=1 oraz tablic wpisów");
            ValidateKeys(report.codeFindings.Select(finding => finding == null ? null : finding.key),
                sourceName);
            ValidateKeys(report.yamlFindings.Select(finding => finding == null ? null : finding.key),
                sourceName);
            return report;
        }

        public static DepthBaselineComparison Compare(
            DepthAuditReport current,
            DepthAuditReport baseline)
        {
            if (current == null) throw new ArgumentNullException(nameof(current));
            if (baseline == null) throw new ArgumentNullException(nameof(baseline));
            var remaining = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var key in Keys(baseline))
            {
                int count;
                remaining.TryGetValue(key, out count);
                remaining[key] = count + 1;
            }

            var newCode = new List<DepthCodeFinding>();
            foreach (var finding in current.codeFindings ?? Array.Empty<DepthCodeFinding>())
                if (!Consume(remaining, finding.key)) newCode.Add(finding);
            var newYaml = new List<DepthYamlFinding>();
            foreach (var finding in current.yamlFindings ?? Array.Empty<DepthYamlFinding>())
                if (!Consume(remaining, finding.key)) newYaml.Add(finding);
            return new DepthBaselineComparison(newCode.ToArray(), newYaml.ToArray());
        }

        static IEnumerable<string> Keys(DepthAuditReport report)
        {
            foreach (var finding in report.codeFindings ?? Array.Empty<DepthCodeFinding>())
                yield return finding.key;
            foreach (var finding in report.yamlFindings ?? Array.Empty<DepthYamlFinding>())
                yield return finding.key;
        }

        static bool Consume(IDictionary<string, int> remaining, string key)
        {
            int count;
            if (string.IsNullOrEmpty(key) || !remaining.TryGetValue(key, out count) || count <= 0)
                return false;
            if (count == 1) remaining.Remove(key);
            else remaining[key] = count - 1;
            return true;
        }

        static void ValidateKeys(IEnumerable<string> keys, string sourceName)
        {
            if (keys.Any(string.IsNullOrWhiteSpace))
                throw Invalid(sourceName, "wpis bez stabilnego klucza");
        }

        static DepthAuditInputException Invalid(string sourceName, string detail)
        {
            return new DepthAuditInputException(
                "Nieprawidłowy baseline " + sourceName + ": " + detail + ".");
        }
    }

    public static class DepthAuditMarkdown
    {
        static readonly string[] ExampleWords =
        {
            "basia", "table", "stol", "stół", "stragan", "stall"
        };

        public static string Build(
            DepthAuditReport report,
            DepthBaselineComparison comparison)
        {
            var builder = new StringBuilder();
            builder.AppendLine("# Raport audytu głębi");
            builder.AppendLine();
            builder.Append("- Wpisy w kodzie: **").Append(report.codeFindings.Length)
                .AppendLine("**.");
            builder.Append("- Wpisy w scenach i prefabach: **").Append(report.yamlFindings.Length)
                .AppendLine("**.");
            builder.Append("- Nowe wpisy spoza baseline: **").Append(comparison.NewCount)
                .AppendLine("**.");
            builder.AppendLine();

            builder.AppendLine("## Klasyfikacja kodu");
            builder.AppendLine();
            builder.AppendLine("| Klasyfikacja | Liczba |");
            builder.AppendLine("|---|---:|");
            foreach (var group in report.codeFindings
                         .GroupBy(finding => finding.classification)
                         .OrderBy(group => group.Key, StringComparer.Ordinal))
                builder.Append("| ").Append(EscapeTable(group.Key)).Append(" | ")
                    .Append(group.Count()).AppendLine(" |");
            builder.AppendLine();

            builder.AppendLine("## Pliki z największą liczbą wpisów");
            builder.AppendLine();
            builder.AppendLine("| Plik | Liczba |");
            builder.AppendLine("|---|---:|");
            foreach (var group in report.codeFindings.Select(finding => finding.path)
                         .Concat(report.yamlFindings.Select(finding => finding.path))
                         .GroupBy(path => path)
                         .OrderByDescending(group => group.Count())
                         .ThenBy(group => group.Key, StringComparer.Ordinal)
                         .Take(10))
                builder.Append("| `").Append(EscapeCode(group.Key)).Append("` | ")
                    .Append(group.Count()).AppendLine(" |");
            builder.AppendLine();

            AppendNewFindings(builder, comparison);
            AppendExamples(builder, report.yamlFindings);
            return builder.ToString();
        }

        static void AppendNewFindings(
            StringBuilder builder,
            DepthBaselineComparison comparison)
        {
            builder.AppendLine("## Nowe wpisy spoza baseline");
            builder.AppendLine();
            if (comparison.NewCount == 0)
            {
                builder.AppendLine("Brak.");
                builder.AppendLine();
                return;
            }
            foreach (var finding in comparison.NewCodeFindings)
                builder.Append("- Kod `").Append(EscapeCode(finding.path)).Append(':')
                    .Append(finding.line).Append("`: `")
                    .Append(EscapeCode(finding.normalizedExpression)).Append("` (")
                    .Append(finding.classification).AppendLine(").");
            foreach (var finding in comparison.NewYamlFindings)
                builder.Append("- YAML `").Append(EscapeCode(finding.path)).Append("`, fileID `")
                    .Append(EscapeCode(finding.fileId)).Append("`, ")
                    .Append(finding.property).Append(" = `")
                    .Append(EscapeCode(finding.value)).AppendLine("`.");
            builder.AppendLine();
        }

        static void AppendExamples(
            StringBuilder builder,
            IEnumerable<DepthYamlFinding> findings)
        {
            builder.AppendLine("## Basia i stacje");
            builder.AppendLine();
            var examples = findings.Where(finding =>
                    ExampleWords.Any(word =>
                        (finding.gameObjectName ?? "").IndexOf(
                            word,
                            StringComparison.OrdinalIgnoreCase) >= 0))
                .Take(30)
                .ToList();
            if (examples.Count == 0)
            {
                builder.AppendLine(
                    "Brak wpisów z nazwami Basia/Table/Stol/Stragan/Stall.");
                return;
            }
            foreach (var finding in examples)
                builder.Append("- `").Append(EscapeCode(finding.path)).Append("`, `")
                    .Append(EscapeCode(finding.gameObjectName)).Append("`, fileID `")
                    .Append(EscapeCode(finding.fileId)).Append("`: ")
                    .Append(finding.property).Append(" = `")
                    .Append(EscapeCode(finding.value)).AppendLine("`.");
        }

        static string EscapeTable(string value)
        {
            return (value ?? "").Replace("|", "\\|");
        }

        static string EscapeCode(string value)
        {
            return (value ?? "").Replace("`", "'");
        }
    }
}
