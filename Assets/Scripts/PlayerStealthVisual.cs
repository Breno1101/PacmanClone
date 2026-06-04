using UnityEngine;

[DisallowMultipleComponent]
public class PlayerStealthVisual : MonoBehaviour
{
    static readonly Color StealthBlue = new Color(0.1f, 0.72f, 1f, 1f);
    static readonly Color StealthGold = new Color(1f, 0.88f, 0.15f, 1f);

    SpriteRenderer body;
    SpriteRenderer glow;
    Animator animator;
    Vector3 baseScale;
    bool wasStealth;
    static readonly int StealthHash = Animator.StringToHash("Stealth");

    void Awake()
    {
        body = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        baseScale = transform.localScale;
        CreateGlow();
    }

    void CreateGlow()
    {
        GameObject glowObject = new GameObject("StealthGlow");
        glowObject.transform.SetParent(transform, false);
        glowObject.transform.localPosition = Vector3.zero;

        glow = glowObject.AddComponent<SpriteRenderer>();
        glow.sprite = body != null ? body.sprite : null;
        glow.sortingLayerID = body != null ? body.sortingLayerID : 0;
        glow.sortingOrder = body != null ? body.sortingOrder - 1 : -1;
        glow.enabled = false;
    }

    void LateUpdate()
    {
        if (body == null)
            return;

        bool stealthActive = PlayerStealthMode.IsActive;

        if (animator != null)
            animator.SetBool(StealthHash, stealthActive);

        if (!stealthActive)
        {
            body.color = Color.white;

            if (wasStealth)
                transform.localScale = baseScale;

            baseScale = transform.localScale;

            if (glow != null)
                glow.enabled = false;

            wasStealth = false;
            return;
        }

        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 9f);
        body.color = Color.Lerp(StealthBlue, StealthGold, pulse);

        float scaleBoost = 1f + 0.14f * pulse;
        transform.localScale = baseScale * scaleBoost;

        if (glow != null)
        {
            glow.enabled = true;
            glow.sprite = body.sprite;
            glow.transform.localScale = Vector3.one * (1.45f + 0.1f * pulse);
            glow.color = new Color(0.15f, 0.85f, 1f, 0.35f + 0.25f * pulse);
        }

        wasStealth = true;
    }

    public void RefreshBaseScale()
    {
        baseScale = transform.localScale;
    }
}
