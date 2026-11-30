using UnityEngine;

namespace Tavern
{
    /// <summary>Bloom (glows, fire, lanterns), warm colour grading and a soft vignette on the main camera.</summary>
    [RequireComponent(typeof(Camera))]
    public class PostFX : MonoBehaviour
    {
        public float threshold = 0.95f, intensity = 0.55f, contrast = 1.05f, saturation = 1.06f, vignette = 0.85f;
        public Color tint = new Color(1.03f, 1.0f, 0.95f);
        Material mat;
        const int Iterations = 4;
        readonly RenderTexture[] chain = new RenderTexture[Iterations];

        void Awake()
        {
            var sh = Shader.Find("Tavern/PostFX");
            if (sh == null || !sh.isSupported) { enabled = false; return; }
            mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (mat == null) { Graphics.Blit(src, dst); return; }
            mat.SetFloat("_Threshold", threshold);
            mat.SetFloat("_Intensity", intensity);
            mat.SetFloat("_Contrast", contrast);
            mat.SetFloat("_Saturation", saturation);
            mat.SetFloat("_Vignette", vignette);
            mat.SetColor("_Tint", tint);

            int w = src.width / 2, h = src.height / 2;
            var fmt = src.format;
            RenderTexture cur = null;
            int n = 0;
            for (; n < Iterations; n++)
            {
                if (w < 8 || h < 8) break;
                chain[n] = RenderTexture.GetTemporary(w, h, 0, fmt);
                chain[n].filterMode = FilterMode.Bilinear;
                Graphics.Blit(n == 0 ? src : cur, chain[n], mat, n == 0 ? 0 : 1);
                cur = chain[n];
                w /= 2; h /= 2;
            }
            for (int i = n - 2; i >= 0; i--)
            {
                Graphics.Blit(cur, chain[i], mat, 2);
                cur = chain[i];
            }
            mat.SetTexture("_Bloom", cur);
            Graphics.Blit(src, dst, mat, 3);
            for (int i = 0; i < n; i++) { RenderTexture.ReleaseTemporary(chain[i]); chain[i] = null; }
        }
    }
}
