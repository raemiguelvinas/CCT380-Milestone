using UnityEngine;
using UnityEngine.UI;

// shows an icon over the enemy when it spots the player and a different one when it has lost sight of them
// it is drawn on a screen space overlay canvas so it shows through walls
// every frame the enemy's head position is turned into a screen position and the icon is moved there
// enemies add this to themselves so nothing has to be set up on the prefabs
public class EnemyAlertIcon : MonoBehaviour
{
    private enum Mode { None, Spotted, Searching, Hiding }

    private static Canvas sharedCanvas;

    private EnemyAI enemy;
    private AlertIconConfig config;
    private Image image;
    private RectTransform rect;
    private Camera cam;

    private Mode mode = Mode.None;
    private float modeTime;
    private bool wasSeeing;

    // what the icon looked like when it started hiding so it shrinks from there
    private float shownScale;
    private float shownAlpha;
    private float shownAngle;
    private Color baseColor = Color.white;

    private void Awake()
    {
        enemy = GetComponent<EnemyAI>();
    }

    private void Start()
    {
        config = enemy.AlertIcons;
        if (config == null)
        {
            Debug.LogError($"{name}: No AlertIconConfig assigned. Using defaults.", this);
            config = ScriptableObject.CreateInstance<AlertIconConfig>();
        }

        GameObject holder = new GameObject("AlertIcon");
        holder.transform.SetParent(getCanvas().transform, false);
        rect = holder.AddComponent<RectTransform>();
        image = holder.AddComponent<Image>();
        image.raycastTarget = false;
        image.preserveAspect = true;
        image.enabled = false;
    }

    private void OnDestroy()
    {
        if (image != null)
        {
            Destroy(image.gameObject);
        }
    }

    private void OnDisable()
    {
        mode = Mode.None;
        if (image != null)
        {
            image.enabled = false;
        }
    }

    // one canvas is shared by every icon
    private Canvas getCanvas()
    {
        if (sharedCanvas != null)
        {
            return sharedCanvas;
        }

        GameObject go = new GameObject("EnemyAlertCanvas");
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = config.canvasSortOrder;

        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        sharedCanvas = canvas;
        return canvas;
    }

    // decides which icon should be showing and the drawing happens in late update after the enemy has moved
    private void Update()
    {
        if (image == null)
        {
            return;
        }

        // a dead enemy loses its icon at once
        if (enemy.IsDead)
        {
            mode = Mode.None;
            wasSeeing = false;
            return;
        }

        bool alerted = enemy.IsAlerted;
        bool sees = alerted && enemy.SeesPlayer;

        if (!alerted)
        {
            // it gave up or got stunned or grabbed so the icon goes away
            if (mode == Mode.Spotted || mode == Mode.Searching)
            {
                startHiding();
            }
            wasSeeing = false;
            return;
        }

        // seeing the player after not seeing them is a fresh spot and that includes the first time
        if (sees && !wasSeeing)
        {
            startSpotted();
        }
        wasSeeing = sees;

        // it has been without sight for a bit so it starts looking
        if (!sees && enemy.TimeSinceSeen >= config.searchDelay && mode != Mode.Searching)
        {
            startSearching();
        }
    }

    private void startSpotted()
    {
        mode = Mode.Spotted;
        modeTime = 0f;
        image.sprite = config.spottedSprite;
        baseColor = config.spottedColor;
        rect.sizeDelta = new Vector2(config.spottedSize, config.spottedSize);
    }

    private void startSearching()
    {
        mode = Mode.Searching;
        modeTime = 0f;
        image.sprite = config.searchingSprite;
        baseColor = config.searchingColor;
        rect.sizeDelta = new Vector2(config.searchingSize, config.searchingSize);
    }

    private void startHiding()
    {
        mode = Mode.Hiding;
        modeTime = 0f;
    }

    private void LateUpdate()
    {
        if (image == null)
        {
            return;
        }

        if (mode == Mode.None)
        {
            image.enabled = false;
            return;
        }

        modeTime += Time.deltaTime;

        float scale = 1f;
        float alpha = 1f;
        float angle = 0f;

        switch (mode)
        {
            case Mode.Spotted:
            {
                // grows from tiny to full size and overshoots on the way
                float t = Mathf.Clamp01(modeTime / Mathf.Max(config.spottedPopTime, 0.0001f));

                // plain lerp clamps at the end value so the unclamped one is needed to let it go past
                scale = Mathf.LerpUnclamped(config.spottedStartScale, 1f, easeOutBack(t, config.spottedOvershoot));

                if (modeTime >= config.spottedHoldTime)
                {
                    shownScale = scale;
                    shownAlpha = alpha;
                    shownAngle = angle;
                    startHiding();
                }
                break;
            }

            case Mode.Searching:
            {
                // fades and grows in slowly at first and then faster
                float appear = Mathf.Clamp01(modeTime / Mathf.Max(config.searchAppearTime, 0.0001f));
                float eased = easeIn(appear);
                scale = Mathf.Lerp(config.searchStartScale, 1f, eased);
                alpha = eased;

                // turns into place quickly at first and then slowly settles
                float turn = Mathf.Clamp01(modeTime / Mathf.Max(config.searchRotateTime, 0.0001f));
                angle = Mathf.Lerp(config.searchStartAngle, 0f, easeOutCubic(turn));

                shownScale = scale;
                shownAlpha = alpha;
                shownAngle = angle;
                break;
            }

            case Mode.Hiding:
            {
                float t = Mathf.Clamp01(modeTime / Mathf.Max(config.hideTime, 0.0001f));
                float eased = easeIn(t);
                scale = Mathf.Lerp(shownScale, 0f, eased);
                alpha = Mathf.Lerp(shownAlpha, 0f, eased);
                angle = shownAngle;
                if (t >= 1f)
                {
                    mode = Mode.None;
                    image.enabled = false;
                    return;
                }
                break;
            }
        }

        // remembered every frame so hiding can start from wherever the icon is
        if (mode == Mode.Spotted || mode == Mode.Searching)
        {
            shownScale = scale;
            shownAlpha = alpha;
            shownAngle = angle;
        }

        place(scale, alpha, angle);
    }

    // puts the icon over the enemy's head
    // puts the icon over the enemy's head and shrinks it with distance
    // when the enemy is off screen the icon stops at the edge of the screen on the side the enemy is on
    private void place(float scale, float alpha, float angle)
    {
        if (cam == null)
        {
            cam = Camera.main;
            if (cam == null)
            {
                image.enabled = false;
                return;
            }
        }

        Vector3 world = enemy.transform.position + Vector3.up * (enemy.HeadHeight + config.heightOffset);
        Vector3 viewport = cam.WorldToViewportPoint(world);

        // things look smaller the further away they are
        // so the size is the reference distance divided by the real distance and that makes twice as far half the size
        // the limits stop it getting too tiny to read or too huge up close
        float distance = Vector3.Distance(cam.transform.position, world);
        float distanceScale = Mathf.Clamp(config.referenceDistance / Mathf.Max(distance, 0.01f), config.minDistanceScale, config.maxDistanceScale);

        // how far from the middle of the screen the enemy is where a half is the edge of the screen
        float offsetX = viewport.x - 0.5f;
        float offsetY = viewport.y - 0.5f;

        // a point behind the camera lands mirrored so flipping the offset points it to the right side
        bool behind = viewport.z < 0f;
        if (behind)
        {
            offsetX = -offsetX;
            offsetY = -offsetY;
        }

        // how far from the middle the icon may go as a fraction of the screen
        // that is a half minus the margin and the margin in pixels is divided by the screen size to get a fraction
        float canvasScale = image.canvas.scaleFactor;
        float limitX = Mathf.Max(0.5f - config.edgeMargin * canvasScale / Screen.width, 0.05f);
        float limitY = Mathf.Max(0.5f - config.edgeMargin * canvasScale / Screen.height, 0.05f);

        float absX = Mathf.Abs(offsetX);
        float absY = Mathf.Abs(offsetY);
        if (behind || absX > limitX || absY > limitY)
        {
            // exactly behind has no side to pick so it goes to the bottom
            if (absX < 0.0001f && absY < 0.0001f)
            {
                offsetY = -0.0001f;
                absY = 0.0001f;
            }

            // slide the offset along its own direction until it touches the edge of the allowed box
            // whichever side it reaches first decides how much it is scaled by
            float fitX = limitX / Mathf.Max(absX, 0.0001f);
            float fitY = limitY / Mathf.Max(absY, 0.0001f);
            float fit = Mathf.Min(fitX, fitY);
            offsetX *= fit;
            offsetY *= fit;
        }

        image.enabled = true;

        // on an overlay canvas the object's position is a screen pixel position
        rect.position = new Vector3((0.5f + offsetX) * Screen.width, (0.5f + offsetY) * Screen.height, 0f);
        float finalScale = scale * distanceScale;
        rect.localScale = new Vector3(finalScale, finalScale, 1f);
        rect.localRotation = Quaternion.Euler(0f, 0f, angle);

        Color c = baseColor;
        c.a = baseColor.a * alpha;
        image.color = c;
    }

    // ease out back starts fast and goes past the end value and then settles back onto it
    // take the time minus one and call it u
    // the result is one plus the overshoot plus one times u cubed plus the overshoot times u squared
    // at time zero that comes to exactly zero and at time one it comes to exactly one
    private static float easeOutBack(float t, float overshoot)
    {
        float c3 = overshoot + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + overshoot * u * u;
    }

    // ease in is the time multiplied by itself so it starts slow and gets faster
    private static float easeIn(float t)
    {
        return t * t;
    }

    // ease out cubic is one minus the cube of one minus the time so it starts fast and slows to a stop
    private static float easeOutCubic(float t)
    {
        float u = 1f - t;
        return 1f - u * u * u;
    }
}
