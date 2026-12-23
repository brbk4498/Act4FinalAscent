using Godot;

namespace Act4Placeholder;

// STS1's exported animation frames include floor shadows. Keep their outlines,
// but soften the nearly black oval so it sits naturally on STS2 arena floors.
internal static class ClassicBossShadow
{
    internal static bool NeedsSoftening(string folder) => folder is "awakenedOne" or "timeEater" or "donu" or "deca";

    internal static void SoftenBaked(Image image, string folder, int frameHeight)
    {
        int start = folder switch
        {
            "awakenedOne" => 425,
            "timeEater" => 400,
            "donu" => 410,
            _ => int.MaxValue
        };
        if (start >= frameHeight) return;
        image.Convert(Image.Format.Rgba8);
        var pixels = image.GetData();
        int width = image.GetWidth();
        for (int row = 0; row < image.GetHeight(); row++)
        {
            if (row % frameHeight < start) continue;
            for (int i = 4 * row * width; i < 4 * (row + 1) * width; i += 4)
            {
                byte red = pixels[i], green = pixels[i + 1], blue = pixels[i + 2];
                if (red <= 24 && System.Math.Abs(red - green) <= 2 && System.Math.Abs(green - blue) <= 2)
                    pixels[i + 3] = (byte)(pixels[i + 3] * .65f);
            }
        }
        image.SetData(width, image.GetHeight(), false, Image.Format.Rgba8, pixels);
    }

    internal static void AddSoftShadow(Node2D visuals, AnimatedSprite2D sprite, Vector2 bodySize)
    {
        var texture = new GradientTexture2D
        {
            Width = 128, Height = 64,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(.5f, .5f), FillTo = new Vector2(1f, .5f),
            Gradient = new Gradient
            {
                Colors = new[] { new Color(0f, 0f, 0f, .34f), new Color(0f, 0f, 0f, 0f) },
                Offsets = new[] { 0f, 1f }
            }
        };
        var shadow = new Sprite2D
        {
            Name = "ClassicSoftFloorShadow",
            Texture = texture,
            Position = new Vector2(0f, -4f),
            Scale = new Vector2(bodySize.X * .95f / 128f, .58f),
            ShowBehindParent = false,
            ZIndex = 1
        };
        visuals.AddChild(shadow);
        visuals.MoveChild(shadow, sprite.GetIndex());
    }
}
