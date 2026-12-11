using UnityEngine;

namespace Lucius3Graphics
{
    // The color grade, baked into a lookup texture for the game's own 3D LUT filter (Colorful).
    // It goes on top of the game's own grade, which changes per chapter, so it only pushes the look a bit further:
    // less color, colder (most in the shadows), a soft film contrast and blacks that are not fully crushed.
    internal static class Grade
    {
        public struct Look
        {
            public float Saturation;  // 1 keeps the game's color
            public float Cold;        // how cold and blue it goes, most in the shadows
            public float Contrast;    // soft S curve, 0 is none
            public float Lift;        // raised blacks, like film
            public float Fade;        // pulls bright colors toward grey
        }

        static float Lum(Color c) => c.r * 0.2126f + c.g * 0.7152f + c.b * 0.0722f;

        public static Color Apply(Color c, Look k)
        {
            float l = Lum(c);
            // bright parts lose a bit more color than dark ones
            float sat = k.Saturation * (1f - k.Fade * l);
            c = Color.Lerp(new Color(l, l, l), c, sat);

            var shadow = new Color(0.88f, 0.97f, 1.10f);
            var high = new Color(0.97f, 1.0f, 1.03f);
            float w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(l * 1.6f));
            var tint = Color.Lerp(shadow, high, w);
            c = new Color(c.r * Mathf.Lerp(1, tint.r, k.Cold), c.g * Mathf.Lerp(1, tint.g, k.Cold), c.b * Mathf.Lerp(1, tint.b, k.Cold));

            c.r = S(c.r, k.Contrast); c.g = S(c.g, k.Contrast); c.b = S(c.b, k.Contrast);
            c.r = k.Lift + c.r * (1 - k.Lift); c.g = k.Lift + c.g * (1 - k.Lift); c.b = k.Lift + c.b * (1 - k.Lift);
            c.a = 1;
            return c;
        }

        static float S(float x, float amount)
        {
            x = Mathf.Clamp01(x);
            float s = x * x * (3 - 2 * x);
            return Mathf.Lerp(x, s, amount);
        }

        // the layout the Colorful filter reads: size*size wide, size high, blue picks the tile, green counts down
        public static Texture2D Bake(Look k, int size = 32)
        {
            var t = new Texture2D(size * size, size, TextureFormat.RGB24, false, true) { name = "Lucius3Graphics grade", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color[size * size * size];
            float m = size - 1;
            for (int b = 0; b < size; b++)
                for (int g = 0; g < size; g++)
                    for (int r = 0; r < size; r++)
                    {
                        int y = size - 1 - g;
                        px[b * size + r + y * size * size] = Apply(new Color(r / m, g / m, b / m), k);
                    }
            t.SetPixels(px);
            t.Apply(false, false);
            return t;
        }
    }
}
