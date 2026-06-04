using System.Collections;
using TMPro;
using UnityEngine;

// Banner central de gameplay ("READY!", "NÍVEL 2", etc.), criado em runtime.
public class HudBanner : MonoBehaviour
{
    static HudBanner instance;

    TextMeshProUGUI label;
    Coroutine hideRoutine;

    public static void Show(string message, float duration = 0f)
    {
        HudBanner banner = Ensure();
        if (banner == null || banner.label == null)
            return;

        banner.label.text = message;
        banner.label.gameObject.SetActive(true);

        if (banner.hideRoutine != null)
        {
            banner.StopCoroutine(banner.hideRoutine);
            banner.hideRoutine = null;
        }

        if (duration > 0f)
            banner.hideRoutine = banner.StartCoroutine(banner.HideAfter(duration));
    }

    public static void Hide()
    {
        if (instance != null && instance.label != null)
            instance.label.gameObject.SetActive(false);
    }

    IEnumerator HideAfter(float duration)
    {
        yield return new WaitForSeconds(duration);
        label.gameObject.SetActive(false);
        hideRoutine = null;
    }

    static HudBanner Ensure()
    {
        if (instance != null)
            return instance;

        Canvas canvas = FindGameplayCanvas();
        if (canvas == null)
            return null;

        GameObject host = new GameObject("HudBanner", typeof(RectTransform));
        host.transform.SetParent(canvas.transform, false);
        host.transform.SetAsLastSibling();

        RectTransform rt = host.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, 40f);
        rt.sizeDelta = new Vector2(640f, 110f);

        instance = host.AddComponent<HudBanner>();

        GameObject textObject = new GameObject("BannerText", typeof(RectTransform));
        textObject.transform.SetParent(host.transform, false);

        RectTransform textRt = textObject.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = textObject.AddComponent<TextMeshProUGUI>();
        tmp.text = string.Empty;
        tmp.fontSize = 64;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 0.92f, 0.05f, 1f);
        tmp.outlineWidth = 0.25f;
        tmp.outlineColor = new Color32(0, 40, 140, 255);
        tmp.raycastTarget = false;

        instance.label = tmp;
        textObject.SetActive(false);
        return instance;
    }

    static Canvas FindGameplayCanvas()
    {
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (Canvas canvas in canvases)
        {
            if (canvas.gameObject.name == "PopUps")
                return canvas;
        }

        return canvases.Length > 0 ? canvases[0] : null;
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }
}
