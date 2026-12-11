using System.Reflection;
using UnityEngine;

// turns the guard red while it chases and back to normal while it patrols
// it reads the guard ai's state so the guard ai script doesn't need to change
// the state is private in the guard ai so it's read with reflection
// put this on the same object as the guard ai
// if no materials are assigned it uses the current look for patrol and makes a red copy for chase
[RequireComponent(typeof(GuardAI))]
public class GuardColorSwap : MonoBehaviour
{
    [Tooltip("The renderer to change. Leave empty to use the first one on this object or a child.")]
    public Renderer bodyRenderer;

    [Tooltip("Material while patrolling. Leave empty to keep the current one.")]
    public Material patrolMaterial;

    [Tooltip("Material while chasing. Leave empty to use a red copy of the patrol one.")]
    public Material chaseMaterial;

    private GuardAI guard;
    private FieldInfo stateField;
    private bool wasChasing;
    private Material createdChaseMaterial;

    private void Awake()
    {
        guard = GetComponent<GuardAI>();
        stateField = typeof(GuardAI).GetField("state", BindingFlags.Instance | BindingFlags.NonPublic);

        if (stateField == null)
        {
            Debug.LogError($"{name}: couldn't find the state field on GuardAI so the color swap is off.", this);
            enabled = false;
            return;
        }

        if (bodyRenderer == null)
        {
            bodyRenderer = GetComponentInChildren<Renderer>();
        }

        if (bodyRenderer == null)
        {
            Debug.LogError($"{name}: no renderer found for the color swap.", this);
            enabled = false;
            return;
        }

        if (patrolMaterial == null)
        {
            patrolMaterial = bodyRenderer.sharedMaterial;
        }

        if (chaseMaterial == null)
        {
            Debug.LogWarning($"{name}: no chase material assigned so a red copy of the patrol material is used.", this);
            createdChaseMaterial = new Material(patrolMaterial);
            createdChaseMaterial.color = Color.red;
            chaseMaterial = createdChaseMaterial;
        }

        applyLook();
    }

    private void Update()
    {
        GuardAI.AIState state = (GuardAI.AIState)stateField.GetValue(guard);
        bool chasing = state == GuardAI.AIState.Chase;

        // only swap when the state actually changes
        if (chasing != wasChasing)
        {
            wasChasing = chasing;
            applyLook();
        }
    }

    private void applyLook()
    {
        if (wasChasing)
        {
            bodyRenderer.sharedMaterial = chaseMaterial;
        }
        else
        {
            bodyRenderer.sharedMaterial = patrolMaterial;
        }
    }

    // the red copy is made at runtime so clean it up
    private void OnDestroy()
    {
        if (createdChaseMaterial != null)
        {
            Destroy(createdChaseMaterial);
        }
    }
}
