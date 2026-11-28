using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem; 

public class InteractionProbe : MonoBehaviour
{
    public float range = 3f;
    public LayerMask interactLayer;
    
    [Tooltip("Drag your MainCamera here")]
    [SerializeField] private Camera playerCamera; 

    private ScanController _scanController;

    private void Start()
    {
        if (playerCamera == null)
        {
            playerCamera = Camera.main;
        }
        _scanController = FindAnyObjectByType<ScanController>();
    }

    private void Update()
    {
        if (Morsoul.Core.PauseMenuController.AnyModalOrPauseOpen ||
            Morsoul.Dev.DevMenuOverlay.IsOpen)
        {
            HUDManager.Instance?.HideInteractionPrompt();
            return;
        }
        if (playerCamera == null) return;

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, range, interactLayer))
        {
            if (hit.collider.TryGetComponent(out ClueNode clue))
            {
                if (_scanController == null)
                    _scanController = ScanController.Instance != null ? ScanController.Instance : FindAnyObjectByType<ScanController>();
                var core = Morsoul.Core.CoreRuntime.Instance;
                var session = core?.Session;
                bool isScanning = _scanController != null && _scanController.IsScanning;

                bool canAcquire = Morsoul.Core.ClueAcquisition.TryCanAcquire(core, clue.id, out var clueData, out string lockReason);
                bool needsAether = clue.requiredTool == ClueNode.Tool.AetherSight || clue.requiredTool == ClueNode.Tool.Both
                    || (clueData != null && (clueData.requiredTool == Morsoul.Data.Tool.AetherSight
                        || clueData.acquisition == Morsoul.Data.AcquisitionMethod.AetherSight
                        || clueData.acquisition == Morsoul.Data.AcquisitionMethod.AetherSightPlusGolemEye));
                bool hasAether = session != null && session.Tools.Contains(Morsoul.Data.Tool.AetherSight);
                bool aetherActive = hasAether && _scanController != null && _scanController.IsAetherSightActive;
                bool needsGolemEye = clue.requiredTool == ClueNode.Tool.GolemEye || clue.requiredTool == ClueNode.Tool.Both
                    || (clueData != null && (clueData.requiredTool == Morsoul.Data.Tool.GolemEye
                        || clueData.acquisition == Morsoul.Data.AcquisitionMethod.GolemEyeScan
                        || clueData.acquisition == Morsoul.Data.AcquisitionMethod.AetherSightPlusGolemEye));
                bool hasGolemEye = session != null && session.Tools.Contains(Morsoul.Data.Tool.GolemEye);

                if (!canAcquire || (needsAether && !aetherActive) || (needsGolemEye && !hasGolemEye))
                {
                    if (clue.state != ClueNode.State.Hidden || isScanning || (needsAether && aetherActive))
                    {
                        string msg = !canAcquire && !string.IsNullOrEmpty(lockReason)
                            ? lockReason
                            : (needsAether && !aetherActive ? "Activate Aether Sight [1] to inspect." : "Required ability is locked.");
                        HUDManager.Instance?.ShowInteractionPrompt("Locked", msg);
                    }
                    else
                    {
                        HUDManager.Instance?.HideInteractionPrompt();
                    }
                    return;
                }

                if (!clue.IsScanned && !isScanning)
                {
                    HUDManager.Instance?.HideInteractionPrompt();
                    return;
                }

                if (!clue.IsScanned && isScanning)
                    clue.MarkScanned();

                HUDManager.Instance.ShowInteractionPrompt("[L-Click] Inspect Clue", clue.defaultDescription);
                if (Mouse.current.leftButton.wasPressedThisFrame)
                {
                    InspectManager.Instance.OpenInspect(clue);
                }
            }
            else if (hit.collider.TryGetComponent(out DialogueTrigger dialogue))
            {
                HUDManager.Instance.ShowInteractionPrompt("[E] Talk", dialogue.dialogueText);
            }
            else if (hit.collider.TryGetComponent(out LockableInteractable interactable))
            {
                HUDManager.Instance.ShowInteractionPrompt(interactable.GetPromptAction(), interactable.GetPromptDescription());
                if (Mouse.current.leftButton.wasPressedThisFrame)
                {
                    interactable.Interact();
                }
            }
        }
        else if (HUDManager.Instance != null)
        {
            HUDManager.Instance.HideInteractionPrompt();
        }
    }
}