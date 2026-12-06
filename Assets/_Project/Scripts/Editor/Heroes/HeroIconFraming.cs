using UnityEngine;

namespace FateBastion.Editor.Heroes
{
    /// <summary>Pure framing math for Render Hero Icons: how far the camera must sit so a box fills the square icon.</summary>
    public static class HeroIconFraming
    {
        /// <summary>
        /// Distance from <paramref name="target"/> along the camera's back axis at which every corner of
        /// <paramref name="bounds"/> fits inside a square frame of <paramref name="fieldOfView"/> degrees.
        /// <paramref name="margin"/> 1 = the widest corner touches the frame edge; larger leaves more room.
        /// </summary>
        public static float FitDistance(Bounds bounds, Vector3 target, Quaternion rotation, float fieldOfView, float margin)
        {
            // Square icon: horizontal and vertical half-angles are equal.
            float tan = Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(margin, 0.01f);
            Quaternion toCamera = Quaternion.Inverse(rotation);
            Vector3 min = bounds.min;
            Vector3 max = bounds.max;
            float distance = 0f;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? min.x : max.x, (i & 2) == 0 ? min.y : max.y,
                    (i & 4) == 0 ? min.z : max.z);
                // Camera space: x right, y up, z forward (towards the model). Depth of the corner is distance + z.
                Vector3 local = toCamera * (corner - target);
                float needed = Mathf.Max(Mathf.Abs(local.x), Mathf.Abs(local.y)) / tan - local.z;
                distance = Mathf.Max(distance, needed);
            }

            return distance;
        }

        /// <summary>
        /// Pixel rectangle around every pixel whose alpha is above <paramref name="alphaThreshold"/> in a square
        /// image of side <paramref name="size"/> (row 0 = bottom, as Texture2D.GetPixels32 returns). False if empty.
        /// </summary>
        public static bool TryGetOpaqueRect(Color32[] pixels, int size, byte alphaThreshold, out RectInt rect)
        {
            int minX = size, minY = size, maxX = -1, maxY = -1;
            for (int y = 0; y < size; y++)
            {
                int row = y * size;
                for (int x = 0; x < size; x++)
                {
                    if (pixels[row + x].a <= alphaThreshold) continue;
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }

            rect = maxX < 0 ? default : new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
            return maxX >= 0;
        }

        /// <summary>
        /// Second framing pass from the first render: <paramref name="shift"/> is how far to slide the camera in its
        /// own right/up plane (metres at the target's depth) to centre the opaque rect, and the return value is the
        /// new distance so the rect's longer side spans 1 / <paramref name="margin"/> of the icon.
        /// </summary>
        public static float RefineFromOpaqueRect(RectInt opaque, int size, float distance, float fieldOfView, float margin,
            out Vector2 shift)
        {
            float metresPerPixel = 2f * distance * Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad) / size;
            float half = size * 0.5f;
            shift = new Vector2((opaque.x + opaque.width * 0.5f - half) * metresPerPixel,
                (opaque.y + opaque.height * 0.5f - half) * metresPerPixel);

            float longest = Mathf.Max(opaque.width, opaque.height);
            float wanted = size / Mathf.Max(margin, 0.01f);
            // Narrow FOV: on-screen size is close to inversely proportional to distance.
            return distance * longest / wanted;
        }

        /// <summary>
        /// Top band of the opaque silhouette for a portrait: rows from the top of the silhouette down to
        /// <paramref name="fraction"/> of its height, and only the columns opaque within those rows. False if empty.
        /// </summary>
        public static bool TryGetPortraitRect(Color32[] pixels, int size, byte alphaThreshold, float fraction,
            out RectInt rect)
        {
            rect = default;
            if (!TryGetOpaqueRect(pixels, size, alphaThreshold, out RectInt full)) return false;
            if (fraction >= 1f)
            {
                rect = full;
                return true;
            }

            int top = full.yMax - 1;
            int bottom = Mathf.Max(full.y, full.yMax - Mathf.CeilToInt(full.height * Mathf.Clamp(fraction, 0.01f, 1f)));
            int minX = size, maxX = -1;
            for (int y = bottom; y <= top; y++)
            {
                int row = y * size;
                for (int x = 0; x < size; x++)
                {
                    if (pixels[row + x].a <= alphaThreshold) continue;
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                }
            }

            if (maxX < 0) return false;
            rect = new RectInt(minX, bottom, maxX - minX + 1, top - bottom + 1);
            return true;
        }

        /// <summary>
        /// Draws a rim of <paramref name="color"/> <paramref name="width"/> pixels wide around the opaque silhouette,
        /// behind it (the hero itself is unchanged). Alpha of the rim follows the nearest silhouette pixel's alpha.
        /// </summary>
        public static Color32[] AddOutline(Color32[] pixels, int size, int width, Color32 color)
        {
            if (width <= 0) return pixels;
            var result = new Color32[pixels.Length];
            int widthSquared = width * width;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    byte rim = 0;
                    for (int dy = -width; dy <= width && rim < 255; dy++)
                    {
                        int sy = y + dy;
                        if (sy < 0 || sy >= size) continue;
                        for (int dx = -width; dx <= width; dx++)
                        {
                            int sx = x + dx;
                            if (sx < 0 || sx >= size || dx * dx + dy * dy > widthSquared) continue;
                            byte a = pixels[sy * size + sx].a;
                            if (a > rim) rim = a;
                        }
                    }

                    // Source-over: the hero pixel on top of the rim.
                    Color32 top = pixels[y * size + x];
                    float topA = top.a / 255f;
                    float rimA = rim / 255f * (color.a / 255f) * (1f - topA);
                    float outA = topA + rimA;
                    if (outA <= 0f)
                    {
                        result[y * size + x] = default;
                        continue;
                    }

                    result[y * size + x] = new Color32(
                        (byte)Mathf.RoundToInt((top.r * topA + color.r * rimA) / outA),
                        (byte)Mathf.RoundToInt((top.g * topA + color.g * rimA) / outA),
                        (byte)Mathf.RoundToInt((top.b * topA + color.b * rimA) / outA),
                        (byte)Mathf.RoundToInt(outA * 255f));
                }
            }

            return result;
        }

        /// <summary>Renderers that belong to the model itself; particles (rarity aura, buff icons) are left out.</summary>
        public static bool IsModelRenderer(Renderer renderer)
        {
            return renderer is SkinnedMeshRenderer || renderer is MeshRenderer;
        }
    }
}
