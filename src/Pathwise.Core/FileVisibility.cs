namespace Pathwise.Core;
public static class FileVisibility
{
    public static bool Includes(FileAttributes attributes, bool showHidden, bool showSystem) =>
        (attributes & FileAttributes.System) != 0 ? showSystem : (attributes & FileAttributes.Hidden) == 0 || showHidden;
}
