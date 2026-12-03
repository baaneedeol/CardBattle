using UnityEngine;

public class CardVisualEffects : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Renderer edgeGlow;
    [SerializeField] private ParticleSystem ambientParticles;

    [Header("Suit Colors")]
    [SerializeField] private Color spadesColor =
        new Color32(184, 216, 255, 255);

    [SerializeField] private Color heartsColor =
        new Color32(255, 64, 89, 255);

    [SerializeField] private Color clubsColor =
        new Color32(57, 229, 140, 255);

    [SerializeField] private Color diamondsColor =
        new Color32(255, 194, 71, 255);

    [Header("Glow Settings")]
    [SerializeField, Range(0f, 1f)]
    private float glowOpacity = 0.8f;

    private MaterialPropertyBlock propertyBlock;

    public void SetSuit(string suit)
    {
        Color glowColor;

        switch (suit.ToLowerInvariant())
        {
            case "s":
            case "spades":
                glowColor = spadesColor;
                break;

            case "h":
            case "hearts":
                glowColor = heartsColor;
                break;

            case "c":
            case "clubs":
                glowColor = clubsColor;
                break;

            case "d":
            case "diamonds":
                glowColor = diamondsColor;
                break;

            default:
                glowColor = Color.white;
                break;
        }
          Debug.Log($"[CardVFX] SetSuit called: {suit}", this);

        SetGlowColor(glowColor);
        SetParticleColor(glowColor);
    }

    private void SetParticleColor(Color color)
    {
        if (ambientParticles == null)
            return;

        var main = ambientParticles.main;
        main.startColor = color;
    }

    private void SetGlowColor(Color color)
    {
        if (edgeGlow == null)
            return;

        if (propertyBlock == null)
            propertyBlock = new MaterialPropertyBlock();

        color.a = glowOpacity;

        edgeGlow.GetPropertyBlock(propertyBlock);

        propertyBlock.SetColor("_BaseColor", color);

        edgeGlow.SetPropertyBlock(propertyBlock);
    }
}