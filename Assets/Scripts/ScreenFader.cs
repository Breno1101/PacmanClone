using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Fade de tela (entrada de fase e transição de nível). Canvas próprio por cima
// de tudo; tempo unscaled.
public class ScreenFader : MonoBehaviour
{
    static ScreenFader instance;

    Image overlay;

    public static void FadeIn(float duration = 0.4f)
    {
        ScreenFader fader = Ensure();
        if (fader != null)
            fader.StartCoroutine(fader.Fade(1f, 0f, duration));
    }

    public static Coroutine FadeOut(float duration = 0.4f)
    {
        ScreenFader fader = Ensure();
        return fader != null ? fader.StartCoroutine(fader.Fade(0f, 1f, duration)) : null;
    }

    IEnumerator Fade(float from, float to, float duration)
    {
        if (overlay == null)
            yield break;

        float elapsed = 0f;
        SetAlpha(from);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            SetAlpha(Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration)));
            yield return null;
        }

        SetAlpha(to);
    }

    void SetAlpha(float alpha)
    {
        if (overlay != null)
            overlay.color = new Color(0f, 0f, 0f, alpha);
    }

    static ScreenFader Ensure()
    {
        if (instance != null)
            return instance;

        GameObject host = new GameObject("ScreenFader", typeof(Canvas));
        Canvas canvas = host.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        GameObject overlayObject = new GameObject("Overlay", typeof(RectTransform), typeof(Image));
        overlayObject.transform.SetParent(host.transform, false);

        RectTransform rt = overlayObject.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        instance = host.AddComponent<ScreenFader>();
        instance.overlay = overlayObject.GetComponent<Image>();
        instance.overlay.color = new Color(0f, 0f, 0f, 0f);
        instance.overlay.raycastTarget = false;

        return instance;
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }
}
