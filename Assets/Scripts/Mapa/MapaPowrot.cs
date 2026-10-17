using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Ember.Mapa
{
    // Przycisk „Mapa” w ogrodzie — dokładany w kodzie tylko wtedy, gdy gracz wszedł do
    // ogrodu z mapy. Scena produkcyjna i jej testy (wczytujące ogród bezpośrednio) bez zmian.
    public static class MapaPowrot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Zarejestruj()
        {
            SceneManager.sceneLoaded -= PoWczytaniu;
            SceneManager.sceneLoaded += PoWczytaniu;
        }

        static void PoWczytaniu(Scene scena, LoadSceneMode tryb)
        {
            if (!MapaRoot.WejscieZMapy || scena.name != MapaRoot.ScenaOgrodu) return;
            if (SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Mapa/" + MapaRoot.ScenaMapy + ".unity") < 0) return;

            var root = new GameObject("PowrotNaMape", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            SceneManager.MoveGameObjectToScene(root, scena);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 2340);
            scaler.matchWidthOrHeight = 0.5f;

            var go = new GameObject("Mapa", typeof(RectTransform), typeof(RoundedGardenPanel), typeof(Button), typeof(GardenButtonPress));
            go.transform.SetParent(root.transform, false);
            var rt = (RectTransform)go.transform;
            // Lewa krawędź, połowa wysokości — z dala od kapsuł walut i dolnej nawigacji.
            rt.anchorMin = rt.anchorMax = new Vector2(0, 0.5f);
            rt.pivot = new Vector2(0, 0.5f);
            rt.anchoredPosition = new Vector2(24, 0);
            rt.sizeDelta = new Vector2(150, 110);
            var img = go.GetComponent<RoundedGardenPanel>();
            img.color = new Color(0.98f, 0.95f, 0.87f, 0.97f);
            img.radius = 26;
            img.border = 4;
            var b = go.GetComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(() =>
            {
                MapaRoot.WejscieZMapy = false;
                SceneManager.LoadScene(MapaRoot.ScenaMapy);
            });

            var tgo = new GameObject("Tekst", typeof(RectTransform), typeof(Text));
            tgo.transform.SetParent(go.transform, false);
            var trt = (RectTransform)tgo.transform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = trt.offsetMax = Vector2.zero;
            var t = tgo.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = 38;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = new Color(0.36f, 0.24f, 0.18f, 1f);
            t.raycastTarget = false;
            t.text = "Mapa";
        }
    }
}
