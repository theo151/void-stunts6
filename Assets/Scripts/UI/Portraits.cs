using System.Collections.Generic;
using UnityEngine;

namespace VoidStunts
{
    /// <summary>
    /// Dialogue portraits rendered from the actual 3D characters: a tiny studio high above the world (layer 30, invisible to the
    /// main camera) with a key and a rim light; each portrait is a head-and-shoulders shot on a soft tinted backdrop, rendered
    /// once into its own texture and cached by character. A portrait request returns the texture at once; the studio fills it
    /// on the next frame. Falls back to the flat painted portrait if anything is missing.
    /// </summary>
    public class Portraits : MonoBehaviour
    {
        const int LAYER = 30, S = 192; static Portraits I;
        static readonly Vector3 STUDIO = new(0, 2600, 0);
        readonly Dictionary<string, RenderTexture> cache = new(); readonly Queue<(string key, PersonLook look, RenderTexture rt)> todo = new();
        Camera cam; Transform stage; Person sitter; Material backdrop; int busyFrames;

        public static Texture For(PersonLook look, string key)
        {
            if (look == null) return Portrait.For(null);
            if (I == null) { var go = new GameObject("PortraitStudio"); I = go.AddComponent<Portraits>(); I.Setup(); }
            key ??= look.GetHashCode().ToString();
            if (I.cache.TryGetValue(key, out var rt) && rt != null) return rt;
            rt = new RenderTexture(S, S, 16, RenderTextureFormat.ARGB32) { name = "Portrait_" + key, antiAliasing = 2 }; rt.Create();
            I.cache[key] = rt; I.todo.Enqueue((key, look, rt)); return rt;
        }
        void Setup()
        {
            DontDestroyOnLoad(gameObject); transform.position = STUDIO;
            stage = new GameObject("Stage").transform; stage.SetParent(transform, false);
            var cg = new GameObject("PortraitCam"); cg.transform.SetParent(transform, false); cam = cg.AddComponent<Camera>();
            cam.cullingMask = 1 << LAYER; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.12f, .1f, .12f, 1); cam.fieldOfView = 22; cam.nearClipPlane = .1f; cam.farClipPlane = 20; cam.enabled = false; cam.allowHDR = false;
            var data = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? cg.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); data.renderPostProcessing = false; data.renderShadows = false;
            cg.transform.localPosition = new Vector3(.55f, 1.62f, 2.45f); cg.transform.LookAt(STUDIO + new Vector3(0, 1.48f, 0));
            // a soft gradient backdrop card behind the sitter
            backdrop = new Material(Lib.Emissive) { name = "Backdrop" }; backdrop.SetFloat("_Intensity", 1);
            var bd = Geo.Obj("Backdrop", transform, Geo.Box(3, 3, .02f), backdrop, new Vector3(-.5f, 1.4f, -1.6f), default, false); bd.transform.LookAt(cg.transform.position); bd.layer = LAYER;
            Light L(string n, Vector3 at, Color c, float i) { var g = new GameObject(n); g.transform.SetParent(transform, false); g.transform.localPosition = at; var l = g.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.intensity = i; l.range = 6; l.cullingMask = 1 << LAYER; return l; }
            L("Key", new Vector3(1.4f, 2.4f, 1.8f), new Color(1f, .9f, .8f), 3.2f); L("Rim", new Vector3(-1.4f, 2.2f, -1f), new Color(1f, .5f, .7f), 3.5f); L("Fill", new Vector3(-.8f, 1.2f, 1.8f), new Color(.6f, .7f, 1f), 1.2f);
        }
        void LateUpdate()
        {
            if (busyFrames > 0) { busyFrames--; if (busyFrames == 0) { cam.enabled = false; if (sitter != null) { Destroy(sitter.t.gameObject); sitter = null; } } return; }
            if (todo.Count == 0) return;
            var (key, look, rt) = todo.Dequeue();
            if (sitter != null) Destroy(sitter.t.gameObject);
            sitter = Person.Make(stage, look, "Sitter"); sitter.t.localPosition = Vector3.zero; sitter.t.localRotation = Quaternion.Euler(0, 18, 0); sitter.lookAt = cam.transform.position; sitter.Animate(0, 0);
            foreach (var tr in sitter.t.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = LAYER;
            sitter.brolly.gameObject.SetActive(false);
            var bg = Color.Lerp(look.accent, new Color(.1f, .08f, .1f), .62f); backdrop.SetColor("_BaseColor", bg); cam.backgroundColor = bg * .6f;
            cam.targetTexture = rt; cam.enabled = true; busyFrames = 2;   // rendered at the end of this frame and the next; then put away
        }
    }
}
