using UnityEngine;

[CreateAssetMenu(menuName = "GJGCase/SpriteLibrary")]
public sealed class SpriteLibrary : ScriptableObject
{
    public Sprite[] defaultIcons; 
    public Sprite[] iconLevel1;  
    public Sprite[] iconLevel2;   
    public Sprite[] iconLevel3;  
    public Sprite balloonSprite;


    [SerializeField] private Color[] colorTints;

    public Color GetTint(int colorId)
    {
        if (colorTints == null || colorTints.Length == 0)
            return Color.white;

        return colorTints[Mathf.Clamp(colorId, 0, colorTints.Length - 1)];
    }

    public Sprite Get(int colorId, IconLevel level)
    {
        colorId = Mathf.Clamp(colorId, 0, defaultIcons.Length - 1);

        return level switch
        {
            IconLevel.Level1 => iconLevel1[colorId],
            IconLevel.Level2 => iconLevel2[colorId],
            IconLevel.Level3 => iconLevel3[colorId],
            _ => defaultIcons[colorId],
        };
    }
}