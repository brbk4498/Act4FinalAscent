using System;
using System.IO;
using Godot;
using FileAccess = Godot.FileAccess;
using Image = Godot.Image;

namespace Act4Placeholder;

// Keep logical paths compatible with older loose-art installations. The game
// mounts the manifest's PCK before the mod starts.
internal static class PackedArt
{
    private static readonly string Root = Path.GetDirectoryName(typeof(PackedArt).Assembly.Location)!;
    internal static bool UseMountedResources = true;

    private static string? ResourcePath(string path)
    {
        string relative = Path.GetRelativePath(Root, path).Replace('\\', '/');
        return relative.StartsWith("assets/", StringComparison.Ordinal)
            ? "res://Act4FinalAscent/" + relative : null;
    }

    private static string? MountedPath(string path)
    {
        if (!UseMountedResources) return null;
        string? resource = ResourcePath(path);
        return resource != null && FileAccess.FileExists(resource) ? resource : null;
    }

    internal static bool Exists(string path) => MountedPath(path) != null || File.Exists(path);

    internal static string ReadText(string path)
    {
        string? resource = MountedPath(path);
        return resource != null ? FileAccess.GetFileAsString(resource) : File.ReadAllText(path);
    }

    internal static Image LoadImage(string path)
    {
        string? resource = MountedPath(path);
        if (resource == null) return Image.LoadFromFile(path);
        byte[] bytes = FileAccess.GetFileAsBytes(resource);
        var image = new Image();
        Error error = Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".png" => image.LoadPngFromBuffer(bytes),
            ".webp" => image.LoadWebpFromBuffer(bytes),
            _ => Error.FileUnrecognized
        };
        if (error != Error.Ok)
        {
            image.Dispose();
            throw new InvalidDataException($"Cannot decode packed artwork {resource}: {error}");
        }
        return image;
    }
}
