using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public static class GhostAppearance
{
    static readonly Color PupilColor = new Color(0.08f, 0.08f, 0.45f, 1f);
    static readonly Vector2Int[] PupilShape =
    {
        new Vector2Int(0, 0),
        new Vector2Int(1,  0),
        new Vector2Int(0,  1),
        new Vector2Int(1,  1)
    };

    static readonly Dictionary<int, Sprite> RecoloredSprites = new Dictionary<int, Sprite>();
    static readonly Dictionary<int, GhostLayout> Layouts = new Dictionary<int, GhostLayout>();
    static readonly Dictionary<int, Sprite> LookSprites = new Dictionary<int, Sprite>();

    static Sprite defaultSourceSprite;

    class GhostLayout
    {
        public int width;
        public int height;
        public Color[] basePixels;
        public List<Vector2Int> leftPupilRel = new List<Vector2Int>();
        public List<Vector2Int> rightPupilRel = new List<Vector2Int>();
        public Vector2Int leftAnchor;
        public Vector2Int rightAnchor;
        public Vector2 pivot;
        public float pixelsPerUnit;
    }

    public static void RegisterDefaultSourceSprite(Sprite sprite)
    {
        if (sprite != null)
            defaultSourceSprite = sprite;
    }

    public static Sprite ResolveSourceSprite(SpriteRenderer renderer)
    {
        if (renderer == null)
            return defaultSourceSprite;

        GhostEyeLook existingLook = renderer.GetComponent<GhostEyeLook>();
        if (existingLook != null)
        {
            Sprite configured = existingLook.GetSourceSprite();
            if (configured != null)
                return configured;
        }

        Sprite current = renderer.sprite;
        if (current != null && IsAssetSprite(current))
            return current;

        return defaultSourceSprite != null ? defaultSourceSprite : current;
    }

    public static void ApplyBodyColor(SpriteRenderer renderer, Color bodyColor)
    {
        if (renderer == null || renderer.sprite == null)
            return;

        Sprite source = ResolveSourceSprite(renderer);
        RegisterDefaultSourceSprite(source);
        ApplyPupilLook(renderer, source, bodyColor, Vector2Int.zero, recolorBody: true);
        renderer.color = Color.white;
    }

    public static void ApplyBodyColor(Image image, Color bodyColor)
    {
        if (image == null || image.sprite == null)
            return;

        image.sprite = GetLookSprite(image.sprite, bodyColor, Vector2Int.zero, recolorBody: true);
        image.color = Color.white;
    }

    public static void ApplyPupilLook(
        SpriteRenderer renderer,
        Sprite source,
        Color bodyColor,
        Vector2Int pupilOffset,
        bool recolorBody,
        bool hideBody = false)
    {
        if (renderer == null || source == null)
            return;

        RegisterDefaultSourceSprite(source);
        renderer.sprite = GetLookSprite(source, bodyColor, pupilOffset, recolorBody, hideBody);
        renderer.color = Color.white;
    }

    static Sprite GetLookSprite(Sprite source, Color bodyColor, Vector2Int pupilOffset, bool recolorBody, bool hideBody = false)
    {
        int cacheKey = HashLook(source.GetInstanceID(), bodyColor, recolorBody, pupilOffset, hideBody);
        if (LookSprites.TryGetValue(cacheKey, out Sprite cached))
            return cached;

        GhostLayout layout = GetLayout(source, bodyColor, recolorBody, hideBody);
        Color[] pixels = (Color[])layout.basePixels.Clone();

        StampPupils(pixels, layout.width, layout.height, layout.leftAnchor, layout.leftPupilRel, pupilOffset);
        StampPupils(pixels, layout.width, layout.height, layout.rightAnchor, layout.rightPupilRel, pupilOffset);

        Texture2D texture = new Texture2D(layout.width, layout.height, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.SetPixels(pixels);
        texture.Apply();

        Sprite lookSprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, layout.width, layout.height),
            layout.pivot,
            layout.pixelsPerUnit);

        LookSprites[cacheKey] = lookSprite;

        if (!recolorBody && pupilOffset == Vector2Int.zero)
        {
            int legacyKey = Hash(source.GetInstanceID(), bodyColor);
            RecoloredSprites[legacyKey] = lookSprite;
        }

        return lookSprite;
    }

    static void StampPupils(
        Color[] pixels,
        int width,
        int height,
        Vector2Int anchor,
        List<Vector2Int> relativePixels,
        Vector2Int offset)
    {
        Vector2Int origin = anchor + offset;

        for (int i = 0; i < relativePixels.Count; i++)
        {
            Vector2Int pixelPos = origin + relativePixels[i];
            if (pixelPos.x < 0 || pixelPos.y < 0 || pixelPos.x >= width || pixelPos.y >= height)
                continue;

            int index = pixelPos.y * width + pixelPos.x;
            if (index < 0 || index >= pixels.Length)
                continue;

            pixels[index] = PupilColor;
        }
    }

    static GhostLayout GetLayout(Sprite source, Color bodyColor, bool recolorBody, bool hideBody = false)
    {
        int layoutKey = HashLayout(source.GetInstanceID(), bodyColor, recolorBody, hideBody);
        if (Layouts.TryGetValue(layoutKey, out GhostLayout cached))
            return cached;

        Texture2D readable = CopyTexture(source.texture);
        Rect rect = source.textureRect;
        int x = Mathf.RoundToInt(rect.x);
        int y = Mathf.RoundToInt(rect.y);
        int width = Mathf.RoundToInt(rect.width);
        int height = Mathf.RoundToInt(rect.height);

        Color[] pixels = readable.GetPixels(x, y, width, height);
        List<Vector2Int> leftEyeWhites = new List<Vector2Int>();
        List<Vector2Int> rightEyeWhites = new List<Vector2Int>();
        int midX = width / 2;

        for (int py = 0; py < height; py++)
        {
            for (int px = 0; px < width; px++)
            {
                Color pixel = pixels[py * width + px];
                if (!IsEyeWhite(pixel))
                    continue;

                Vector2Int pos = new Vector2Int(px, py);
                if (px < midX)
                    leftEyeWhites.Add(pos);
                else
                    rightEyeWhites.Add(pos);
            }
        }

        Vector2Int leftAnchor = AveragePosition(leftEyeWhites);
        Vector2Int rightAnchor = AveragePosition(rightEyeWhites);

        GhostLayout layout = new GhostLayout
        {
            width = width,
            height = height,
            basePixels = new Color[pixels.Length],
            leftAnchor = leftAnchor,
            rightAnchor = rightAnchor,
            pivot = new Vector2(source.pivot.x / rect.width, source.pivot.y / rect.height),
            pixelsPerUnit = source.pixelsPerUnit
        };

        for (int i = 0; i < pixels.Length; i++)
        {
            Color pixel = pixels[i];
            if (pixel.a < 0.05f)
            {
                layout.basePixels[i] = pixel;
                continue;
            }

            if (IsPupil(pixel))
            {
                layout.basePixels[i] = Color.white;
                continue;
            }

            if (IsEyeWhite(pixel))
            {
                layout.basePixels[i] = Color.white;
                continue;
            }

            // hideBody: modo "só olhos" (fantasma comido voltando para casa).
            if (hideBody)
            {
                layout.basePixels[i] = Color.clear;
                continue;
            }

            layout.basePixels[i] = recolorBody
                ? new Color(bodyColor.r, bodyColor.g, bodyColor.b, pixel.a)
                : pixel;
        }

        layout.leftPupilRel.AddRange(PupilShape);
        layout.rightPupilRel.AddRange(PupilShape);

        Layouts[layoutKey] = layout;
        return layout;
    }

    static Vector2Int AveragePosition(List<Vector2Int> positions)
    {
        if (positions.Count == 0)
            return Vector2Int.zero;

        int sumX = 0;
        int sumY = 0;
        for (int i = 0; i < positions.Count; i++)
        {
            sumX += positions[i].x;
            sumY += positions[i].y;
        }

        return new Vector2Int(
            Mathf.RoundToInt((float)sumX / positions.Count),
            Mathf.RoundToInt((float)sumY / positions.Count));
    }

    static bool IsAssetSprite(Sprite sprite)
    {
        return sprite != null && !string.IsNullOrEmpty(sprite.name) && sprite.name.StartsWith("ghost");
    }

    static bool IsEyeWhite(Color pixel)
    {
        return pixel.r > 0.75f && pixel.g > 0.75f && pixel.b > 0.75f;
    }

    static bool IsPupil(Color pixel)
    {
        return pixel.r < 0.45f && pixel.g < 0.45f && pixel.b > 0.35f;
    }

    static Texture2D CopyTexture(Texture2D source)
    {
        RenderTexture renderTarget = RenderTexture.GetTemporary(
            source.width,
            source.height,
            0,
            RenderTextureFormat.ARGB32);

        RenderTexture previous = RenderTexture.active;
        Graphics.Blit(source, renderTarget);
        RenderTexture.active = renderTarget;

        Texture2D copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
        copy.ReadPixels(new Rect(0f, 0f, source.width, source.height), 0, 0);
        copy.Apply();

        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(renderTarget);
        return copy;
    }

    static int Hash(int spriteId, Color color)
    {
        unchecked
        {
            int hash = spriteId;
            hash = (hash * 397) ^ color.r.GetHashCode();
            hash = (hash * 397) ^ color.g.GetHashCode();
            hash = (hash * 397) ^ color.b.GetHashCode();
            return hash;
        }
    }

    static int HashLayout(int spriteId, Color color, bool recolorBody, bool hideBody = false)
    {
        unchecked
        {
            int hash = spriteId;
            hash = (hash * 397) ^ color.r.GetHashCode();
            hash = (hash * 397) ^ color.g.GetHashCode();
            hash = (hash * 397) ^ color.b.GetHashCode();
            hash = (hash * 397) ^ (recolorBody ? 1 : 0);
            hash = (hash * 397) ^ (hideBody ? 4 : 2);
            return hash;
        }
    }

    static int HashLook(int spriteId, Color color, bool recolorBody, Vector2Int offset, bool hideBody = false)
    {
        unchecked
        {
            int hash = HashLayout(spriteId, color, recolorBody, hideBody);
            hash = (hash * 397) ^ 2;
            hash = (hash * 397) ^ offset.x;
            hash = (hash * 397) ^ offset.y;
            return hash;
        }
    }
}
