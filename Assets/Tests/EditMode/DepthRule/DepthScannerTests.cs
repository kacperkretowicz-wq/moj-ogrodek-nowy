using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Ember.Quality.DepthRule.Tests
{
    public class DepthScannerTests
    {
        [Test]
        public void CodeScannerClassifiesEveryRequiredKindAndCompoundAssignment()
        {
            const string source = @"
class Sample
{
    void Apply()
    {
        renderer.sortingOrder = DepthRule.Order(feetY, DepthBand.Actor);
        renderer.sortingOrder = 5000 - Mathf.RoundToInt(transform.position.y * 100);
        renderer.sortingLayerName = ""Default"";
        renderer.sortingOrder = parent.sortingOrder + 2;
        renderer.sortingLayerID = layerId;
        renderer.sortingOrder += delta;
    }
}";

            var findings = DepthCodeScanner.Scan("Assets/Scripts/Sample.cs", source);

            Assert.That(findings, Has.Count.EqualTo(6));
            Assert.That(findings.Count(item => item.classification == "ZGodne"), Is.EqualTo(1));
            Assert.That(findings.Count(item => item.classification == "FormułaY"), Is.EqualTo(1));
            Assert.That(findings.Count(item => item.classification == "Stała"), Is.EqualTo(1));
            Assert.That(findings.Count(item => item.classification == "Względne"), Is.EqualTo(2));
            Assert.That(findings.Count(item => item.classification == "Inne"), Is.EqualTo(1));
            Assert.That(findings.Last().assignmentOperator, Is.EqualTo("+="));
        }

        [Test]
        public void CodeScannerIgnoresCommentsAndStringContents()
        {
            const string source = @"
class Sample
{
    // renderer.sortingOrder = 10;
    /* renderer.sortingLayerID += 2; */
    string text = ""renderer.sortingLayerName = \""Fake\"";"";
    string raw = ""/* renderer.sortingOrder = 30; */"";
    int sortingOrder = 7;
}";

            var findings = DepthCodeScanner.Scan("Assets/Editor/Sample.cs", source);

            Assert.That(findings, Has.Count.EqualTo(1));
            Assert.That(findings[0].line, Is.EqualTo(8));
            Assert.That(findings[0].classification, Is.EqualTo("Stała"));
        }

        [Test]
        public void YamlScannerResolvesSpriteRendererGameObjectName()
        {
            const string yaml = @"%YAML 1.1
--- !u!1 &10
GameObject:
  m_Name: Basia
--- !u!212 &20
SpriteRenderer:
  m_GameObject: {fileID: 10}
  m_SortingLayerID: 0
  m_SortingOrder: 12
";

            var findings = DepthYamlScanner.Scan("Assets/Scenes/Test.unity", yaml);

            Assert.That(findings, Has.Count.EqualTo(1));
            Assert.That(findings[0].componentType, Is.EqualTo("SpriteRenderer"));
            Assert.That(findings[0].fileId, Is.EqualTo("20"));
            Assert.That(findings[0].gameObjectName, Is.EqualTo("Basia"));
            Assert.That(findings[0].property, Is.EqualTo("m_SortingOrder"));
            Assert.That(findings[0].value, Is.EqualTo("12"));
        }

        [Test]
        public void AuditSkipsOnlyGeneratedMapAndW2ScenesNotTheirCode()
        {
            var root = Path.Combine(Path.GetTempPath(), "depth-audit-" + Guid.NewGuid().ToString("N"));
            const string yaml = "%YAML 1.1\n--- !u!212 &20\nSpriteRenderer:\n  m_SortingOrder: 12\n";
            try
            {
                Write(root, "Assets/Scenes/Mapa/MapaOgrodu.unity", yaml);
                Write(root, "Assets/Scenes/Mapa/MapaRecznie.unity", yaml);
                Write(root, "Assets/Scenes/W2/W2Farma.prefab", yaml);
                Write(root, "Assets/Scenes/Inna.unity", yaml);
                Write(root, "Assets/Scripts/Mapa/MapaNowy.cs", "class A { void B() { r.sortingOrder = 3; } }");
                Write(root, "Assets/Editor/W2Farm/W2Nowy.cs", "class C { void D() { r.sortingOrder = 4; } }");

                var report = DepthAudit.ScanProject(root);

                Assert.That(report.yamlFindings.Select(item => item.path),
                    Is.EqualTo(new[] { "Assets/Scenes/Inna.unity", "Assets/Scenes/Mapa/MapaRecznie.unity" }));
                Assert.That(report.codeFindings.Select(item => item.path),
                    Is.EqualTo(new[] { "Assets/Editor/W2Farm/W2Nowy.cs", "Assets/Scripts/Mapa/MapaNowy.cs" }));
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        static void Write(string root, string relativePath, string text)
        {
            var path = Path.Combine(root, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, text);
        }
    }
}
