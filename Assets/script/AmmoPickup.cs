using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class AmmoPickup : MonoBehaviour
{
    [Header("Ammo Settings")]
    public int ammoAmount = 2;

    [Header("Visual Fade-In (M_LitSprite)")]
    public float fadeInDuration = 0.5f;

    [Header("Interaction Settings")]
    public KeyCode interactKey = KeyCode.E;
    public string promptMessage = "[E]";
    public float maxInteractDistance = 2.5f;

    [Header("Audio")]
    public AudioClip pickupSFX;
    [Range(0f, 1f)] public float soundVolume = 1f;

    private bool isAimingAtPickup;
    private bool canInteract;
    private Material pickupMaterial;

    private void Start()
    {
        StartCoroutine(FadeInRoutine());
    }

    private IEnumerator FadeInRoutine()
    {
        Renderer rend = GetComponentInChildren<Renderer>();
        if (rend == null) yield break;

        pickupMaterial = rend.material;
        Color baseColor = pickupMaterial.HasProperty("_Color")
            ? pickupMaterial.GetColor("_Color")
            : Color.white;

        float targetAlpha = baseColor.a > 0f ? baseColor.a : 1f;
        pickupMaterial.SetColor("_Color", new Color(baseColor.r, baseColor.g, baseColor.b, 0f));

        float elapsed = 0f;
        while (elapsed < fadeInDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fadeInDuration);
            float alpha = Mathf.Lerp(0f, targetAlpha, t);
            pickupMaterial.SetColor("_Color", new Color(baseColor.r, baseColor.g, baseColor.b, alpha));
            yield return null;
        }

        pickupMaterial.SetColor("_Color", new Color(baseColor.r, baseColor.g, baseColor.b, targetAlpha));
    }

    private void Update()
    {
        if (PlayerMove.isJumpscareActive) return;
        if (PauseManager.Instance != null && PauseManager.Instance.IsPaused) return;
        if (StageTransitionManager.Instance != null && StageTransitionManager.Instance.IsTransitioning) return;
        if (GameOverManager.Instance != null && GameOverManager.Instance.IsGameOver) return;

        if (isAimingAtPickup)
        {
            Transform player = PlayerMove.PlayerTransform;
            if (player != null)
            {
                float dist = Vector3.Distance(transform.position, player.position);
                if (dist <= maxInteractDistance)
                {
                    if (!canInteract)
                    {
                        canInteract = true;
                        if (CanvasManager.Instance != null)
                            CanvasManager.Instance.SetInteractPrompt(true, promptMessage);
                    }

                    if (Input.GetKeyDown(interactKey))
                        CollectAmmo(player);

                    return;
                }
            }
        }

        if (canInteract)
        {
            canInteract = false;
            if (CanvasManager.Instance != null)
                CanvasManager.Instance.SetInteractPrompt(false);
        }
    }

    private void CollectAmmo(Transform player)
    {
        Gun gun = player.GetComponentInChildren<Gun>(true);
        if (gun == null) return;

        if (pickupSFX != null)
            AudioSource.PlayClipAtPoint(pickupSFX, transform.position, soundVolume);

        if (CanvasManager.Instance != null)
            CanvasManager.Instance.SetInteractPrompt(false);

        gun.GiveAmmo(ammoAmount, gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<Gun>() != null || other.GetComponentInParent<Gun>() != null)
            isAimingAtPickup = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponent<Gun>() != null || other.GetComponentInParent<Gun>() != null)
            isAimingAtPickup = false;
    }

    private void OnDisable()
    {
        if (canInteract && CanvasManager.Instance != null)
            CanvasManager.Instance.SetInteractPrompt(false);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, maxInteractDistance);
    }
}
