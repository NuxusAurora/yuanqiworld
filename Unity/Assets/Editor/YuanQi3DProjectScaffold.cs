namespace YuanQi3D.Editor
{
    /// <summary>Compatibility entry point; existing scenes are never replaced with placeholders.</summary>
    public static class YuanQi3DProjectScaffold
    {
        public static void CreateScenes() => YuanQi3DSliceScaffold.Build();
    }
}
