using System.IO;
using System.Linq;
using Ember.SceneBuild;
using Ember.W2Farm;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// W2 r17: mapa wg zdjęcia właściciela (17.10.2026) — budowa sceny z danych r17 i jej kontrakt.
public sealed class W2R17Tests
{
    W2Build built;
    W2TemporaryScene bootstrap;

    [OneTimeSetUp] public void BuildOnce()
    {
        bootstrap=W2TemporaryScene.SaveEmpty(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single));
        built=W2FarmGenerator.Build(true);
    }
    [OneTimeTearDown] public void Close()
    { try { built?.Dispose(); } finally { bootstrap?.Dispose(); } }

    [Test] public void DataIsRound17()
    { Assert.That(W2R17.IsBuilt(built),Is.True); }

    [Test] public void PlanLogicValidatorPasses()
    {
        var registry=AssetRegistry.Parse(File.ReadAllText(W2FarmGenerator.Data+"w2.registry.json"));
        var report=PlanLogicValidator.Validate(File.ReadAllText(W2FarmGenerator.Data+"w2.plan.json"),registry);
        Assert.That(report.Pass,Is.True,report.ToText());
    }

    [Test] public void ContractAndLayoutValidatorPass()
    {
        var report=W2LayoutValidator.Check(built);
        Assert.That(report.Pass,Is.True,report.ToText());
    }

    [Test] public void EverySignShowsItsCatalogueLevel()
    {
        var expected=W2R17.ExpectedSignNumbers(built);
        Assert.That(expected.Length,Is.GreaterThanOrEqualTo(15));
        foreach(var (id,asset) in expected)
        {
            var item=built.Items.Single(i=>i.id==id);
            Assert.That(item.levelNumber,Is.Not.Null,id);
            Assert.That(AssetDatabase.GetAssetPath(item.levelNumber.sprite),Is.EqualTo(asset),id);
        }
    }

    [Test] public void ClearingsHaveNoFilledDiamondsAndFenceIsSprites()
    {
        Assert.That(built.Items.Where(i=>i.kind=="odblokowanie").All(i=>i.GetComponentsInChildren<MeshRenderer>(true).Length==0),Is.True);
        Assert.That(built.Items.Count(i=>i.kind=="plot_rdzenia"),Is.EqualTo(0));
    }

    [Test] public void ProtectedCoreUnchanged()
    {
        Assert.That(built.Items.Count(i=>i.kind=="grzadka"),Is.EqualTo(24));
        Assert.That(built.Items.Count(i=>i.kind=="grzadka"&&i.protectedObject),Is.EqualTo(6));
        Assert.That(built.Items.Count(i=>i.kind=="roslina"),Is.EqualTo(36));
        Assert.That(built.Items.Single(i=>i.id=="T").protectedObject,Is.True);
    }
}
