using UnityEngine;

public sealed class PopVfxInstance : MonoBehaviour
{
    [SerializeField] private ParticleSystem rootPs;
    [SerializeField] private ParticleSystem dropsPs;

    private void Awake()
    {
        if (rootPs == null) rootPs = GetComponent<ParticleSystem>();

        if (dropsPs == null)
        {
            Transform t = transform.Find("Drops");
            if (t != null) dropsPs = t.GetComponent<ParticleSystem>();
        }
    }

    public void SetDropsSprite(Sprite sprite)
    {
        if (dropsPs == null || sprite == null) return;

        var tex = dropsPs.textureSheetAnimation;
        tex.enabled = true;
        tex.mode = ParticleSystemAnimationMode.Sprites;

        // En az 1 sprite olduğundan emin ol
        if (tex.spriteCount == 0)
            tex.AddSprite(sprite);
        else
            tex.SetSprite(0, sprite);
    }

    public void PlayAll()
    {
        if (rootPs != null) { rootPs.Clear(true); rootPs.Play(true); }
    }

    public float GetMaxLifetime()
    {
        if (rootPs == null) return 0.5f;
        var main = rootPs.main;
        return main.startLifetime.constantMax;
    }
}