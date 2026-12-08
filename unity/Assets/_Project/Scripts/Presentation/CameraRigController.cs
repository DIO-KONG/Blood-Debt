using BloodDebt.Core;
using Unity.Cinemachine;
using UnityEngine;

namespace BloodDebt.Presentation
{
    /// <summary>
    /// Binds Cinemachine 3 camera tracking to PlayerRoot in LateUpdate alongside PixelPerfectCamera.
    /// </summary>
    [RequireComponent(typeof(CinemachineCamera))]
    public sealed class CameraRigController : MonoBehaviour
    {
        [SerializeField] private CinemachineCamera virtualCamera;
        [SerializeField] private CinemachinePositionComposer positionComposer;
        [SerializeField] private float hunterLead = 0.22f;
        [SerializeField] private float viegoLead = 0.35f;

        private void Awake()
        {
            if (virtualCamera == null) virtualCamera = GetComponent<CinemachineCamera>();
            if (positionComposer == null) positionComposer = GetComponent<CinemachinePositionComposer>();
        }

        private void OnEnable()
        {
            GameEventBus.OnPlayerSpawned += HandlePlayerSpawned;
            GameEventBus.OnFormChanged += HandleFormChanged;
        }

        private void OnDisable()
        {
            GameEventBus.OnPlayerSpawned -= HandlePlayerSpawned;
            GameEventBus.OnFormChanged -= HandleFormChanged;
        }

        private void Start()
        {
            if (virtualCamera != null && virtualCamera.Target.TrackingTarget == null)
            {
                GameObject pGo = GameObject.Find("PlayerRoot");
                if (pGo != null)
                {
                    BindTarget(pGo.transform);
                }
            }
        }

        public void BindTarget(Transform target)
        {
            if (virtualCamera == null || target == null) return;
            var t = virtualCamera.Target;
            t.TrackingTarget = target;
            virtualCamera.Target = t;
            virtualCamera.PreviousStateIsValid = false;
        }

        private void HandlePlayerSpawned(Transform playerTransform)
        {
            BindTarget(playerTransform);
        }

        private void HandleFormChanged(PlayerForm form)
        {
            if (positionComposer == null) return;
            var lookahead = positionComposer.Lookahead;
            lookahead.Enabled = true;
            lookahead.Time = form == PlayerForm.Viego ? viegoLead : hunterLead;
            lookahead.Smoothing = 6f;
            positionComposer.Lookahead = lookahead;
        }
    }
}
