using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Changes scenes: the picture is drawn into a burning point, the next scene comes back out of it (Realm/Iris). Survives scene loads.
public class SceneFader : MonoBehaviour {
    static SceneFader instance;
    Image overlay;
    Material iris;
    bool busy;
    string pending;

    static SceneFader I {
        get {
            if (instance != null) return instance;
            GameObject go = new GameObject("[SceneFader]");
            DontDestroyOnLoad(go);
            Canvas c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 1000;
            go.AddComponent<GraphicRaycaster>();   // so the overlay swallows clicks meanwhile (no double 'Next level')
            instance = go.AddComponent<SceneFader>();
            instance.overlay = UIKit.Img(go.transform, null, Color.white, "Iris");
            instance.overlay.rectTransform.Fill();
            instance.overlay.material = instance.iris = new Material(Resources.Load<Shader>("Realm/Iris"));
            instance.overlay.gameObject.SetActive(false);
            return instance;
        }
    }

    // A load requested while another runs goes next.
    public static void Load(string scene) {
        if (I.busy) { I.pending = scene; return; }
        I.StartCoroutine(I.Run(scene));
    }

    IEnumerator Run(string scene) {
        busy = true;
        overlay.raycastTarget = true;
        overlay.gameObject.SetActive(true);
        yield return Turn(1f, 0f, 0.42f);
        while (scene != null) {
            pending = null;
            TimeFX.Reset();
            AsyncOperation op = SceneManager.LoadSceneAsync(scene);
            while (op != null && !op.isDone) yield return null;
            yield return null;
            scene = pending;   // a load requested while this one ran goes next instead of being lost
        }
        overlay.raycastTarget = false;
        yield return Turn(0f, 1f, 0.6f);
        overlay.gameObject.SetActive(false);
        busy = false;
    }

    IEnumerator Turn(float from, float to, float seconds) {
        iris.SetFloat("_Aspect", Screen.width / (float)Mathf.Max(1, Screen.height));
        for (float t = 0f; t < seconds; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f)) {
            float k = t / seconds;
            iris.SetFloat("_Open", Mathf.Lerp(from, to, to < from ? 1f - (1f - k) * (1f - k) : k * k));
            yield return null;
        }
        iris.SetFloat("_Open", to);
    }
}
