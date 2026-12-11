using UnityEngine;

// the icons that pop up over an enemy when it spots the player and when it loses sight of them
// one asset is shared by every enemy and the enemies point at it
[CreateAssetMenu(fileName = "AlertIconConfig", menuName = "Config/Alert Icons")]
public class AlertIconConfig : ScriptableObject
{
    [Header("Sprites")]
    [Tooltip("Shown when an enemy spots the player.")]
    public Sprite spottedSprite;
    [Tooltip("Shown when an enemy has lost sight of the player and is looking for them.")]
    public Sprite searchingSprite;
    public Color spottedColor = new Color(1f, 0.15f, 0.15f, 1f);
    public Color searchingColor = new Color(1f, 0.85f, 0.2f, 1f);

    [Header("Placement")]
    [Tooltip("Icon size in pixels on a 1920 by 1080 screen when the enemy is at the reference distance. It shrinks and grows from there with distance.")]
    public float spottedSize = 110f;
    public float searchingSize = 100f;
    [Tooltip("How far above the enemy's eyes the icon floats in meters.")]
    public float heightOffset = 0.6f;
    [Tooltip("Distance in meters where the icon is its normal size. Twice as far looks half the size and half as far looks twice the size.")]
    public float referenceDistance = 10f;
    [Tooltip("The smallest the distance can make the icon as a fraction of its normal size so far away enemies stay readable.")]
    public float minDistanceScale = 0.35f;
    [Tooltip("The biggest the distance can make the icon as a fraction of its normal size so a close enemy doesn't cover the screen.")]
    public float maxDistanceScale = 1.6f;
    [Tooltip("How far in from the screen edge in pixels on a 1920 by 1080 screen an icon stops when its enemy is off screen.")]
    public float edgeMargin = 70f;
    
[Tooltip("Draw order of the icon canvas. Keep it below your HUD canvas so the HUD stays on top.")]
    public int canvasSortOrder = -20;

    [Header("Spotted icon")]
    [Tooltip("Scale the icon starts at. It grows from here to full size.")]
    public float spottedStartScale = 0.05f;
    [Tooltip("Seconds it takes to grow to full size.")]
    public float spottedPopTime = 0.3f;
    [Tooltip("How far past full size it grows before settling back. Higher is bouncier. 0 means no overshoot.")]
    public float spottedOvershoot = 2.5f;
    [Tooltip("Seconds the icon stays up before shrinking away, counted from when it appears.")]
    public float spottedHoldTime = 1.2f;

    [Header("Searching icon")]
    [Tooltip("Seconds without sight of the player before the icon appears. If this is longer than the enemy's lose sight time it never shows.")]
    public float searchDelay = 0.8f;
    [Tooltip("Seconds it takes to fade and grow in. It starts slow and speeds up.")]
    public float searchAppearTime = 0.5f;
    public float searchStartScale = 0.5f;
    [Tooltip("Seconds it takes to turn into place. It starts fast and slows down as it settles.")]
    public float searchRotateTime = 1.1f;
    [Tooltip("Degrees it starts turned away from upright.")]
    public float searchStartAngle = 120f;

    [Header("Hiding")]
    [Tooltip("Seconds it takes to shrink away when the enemy gives up or the icon's time is up.")]
    public float hideTime = 0.2f;
}
