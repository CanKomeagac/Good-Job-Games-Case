public static class IconLevelCalculator
{
    public static IconLevel LevelForSize(int size, BoardConfig cfg)
    {
        if (size > cfg.C) return IconLevel.Level3;
        if (size > cfg.B) return IconLevel.Level2;
        if (size > cfg.A) return IconLevel.Level1;
        return IconLevel.Default;
    }
}