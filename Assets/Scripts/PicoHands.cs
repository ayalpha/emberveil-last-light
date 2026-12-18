using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using UnityEngine.XR.Management;
#if ENABLE_PICO_XR_SDK
using ByteDance.PICO.XR;
#endif

namespace Emberveil
{
    [DefaultExecutionOrder(-100)]
    public sealed class PicoHands : MonoBehaviour
    {
        private readonly PinchGate cast = new PinchGate();
        private Camera view;
        private Vector3 heightOffset;
        private bool focused = true;
        private bool paused;
        private bool leftArmed;

        public bool NativeRequested { get; private set; }
        public bool IsPico { get; private set; }
        public bool HeadTracked { get; private set; }
        public bool Ready { get; private set; }
        public bool CastPressed { get; private set; }
        public bool WardHeld { get; private set; }
        public bool StartPressed { get; private set; }
        public bool HasFocus { get { return focused && !paused; } }
        public Ray Aim { get; private set; }

        public void Initialize(Camera camera)
        {
            view = camera;
            NativeRequested = Application.platform == RuntimePlatform.Android;
#if UNITY_ANDROID && !UNITY_EDITOR && ENABLE_PICO_XR_SDK
            XRGeneralSettings settings = XRGeneralSettings.Instance;
            IsPico = settings != null && settings.Manager != null && settings.Manager.activeLoader is PXR_Loader;
            if (!IsPico)
            {
                Debug.LogError("PICO XR loader is inactive. Check the saved Android XR provider settings.");
                return;
            }
            view.transform.localPosition = Vector3.up * 1.65f;
            view.transform.localRotation = Quaternion.identity;
            gameObject.AddComponent<PXR_Manager>();
            List<XRInputSubsystem> inputs = new List<XRInputSubsystem>();
            SubsystemManager.GetSubsystems(inputs);
            bool floor = false;
            foreach (XRInputSubsystem input in inputs)
                if (input.running) floor |= input.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
            heightOffset = floor ? Vector3.zero : Vector3.up * 1.65f;
            Application.onBeforeRender += UpdateHead;
#endif
        }

        private void UpdateHead()
        {
            if (!IsPico || !HasFocus || !isActiveAndEnabled) return;
            InputDevice head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            bool tracked;
            Vector3 position;
            Quaternion rotation;
            HeadTracked = head.TryGetFeatureValue(CommonUsages.isTracked, out tracked) && tracked
                && head.TryGetFeatureValue(CommonUsages.centerEyePosition, out position)
                && head.TryGetFeatureValue(CommonUsages.centerEyeRotation, out rotation);
            if (!HeadTracked) return;
            // Read both values again after the validity checks to avoid using a
            // partial pose. The same origin offset is applied to hand rays.
            head.TryGetFeatureValue(CommonUsages.centerEyePosition, out position);
            head.TryGetFeatureValue(CommonUsages.centerEyeRotation, out rotation);
            view.transform.localPosition = heightOffset + position;
            view.transform.localRotation = rotation;
        }

        private void Update()
        {
            CastPressed = WardHeld = StartPressed = Ready = false;
            if (!HasFocus) { ResetGestures(); return; }
            if (!NativeRequested)
            {
                HeadTracked = true;
                Ready = true;
                Mouse mouse = Mouse.current;
                Keyboard keyboard = Keyboard.current;
                Aim = mouse == null ? new Ray(view.transform.position, view.transform.forward)
                    : view.ScreenPointToRay(mouse.position.ReadValue());
                CastPressed = mouse != null && mouse.leftButton.wasPressedThisFrame;
                WardHeld = mouse != null && mouse.rightButton.isPressed;
                StartPressed = keyboard != null && keyboard.enterKey.wasPressedThisFrame;
                return;
            }
#if UNITY_ANDROID && !UNITY_EDITOR && ENABLE_PICO_XR_SDK
            if (!IsPico) { ResetGestures(); return; }
            UpdateHead();
            HandAimState right = new HandAimState();
            HandAimState left = new HandAimState();
            HandAimStatus valid = HandAimStatus.AimComputed | HandAimStatus.AimRayValid;
            bool rightValid = HeadTracked && PXR_HandTracking.GetAimState(HandType.HandRight, ref right)
                && (right.aimStatus & valid) == valid;
            bool leftValid = HeadTracked && PXR_HandTracking.GetAimState(HandType.HandLeft, ref left)
                && (left.aimStatus & valid) == valid;
            bool rightPinch = (right.aimStatus & HandAimStatus.AimIndexPinching) != 0;
            bool leftPinch = (left.aimStatus & HandAimStatus.AimIndexPinching) != 0;
            CastPressed = cast.Poll(rightValid, rightPinch);
            if (!leftValid) leftArmed = false;
            else if (!leftPinch) leftArmed = true;
            WardHeld = leftValid && leftArmed && leftPinch;
            Ready = rightValid;
            if (rightValid)
            {
                Transform origin = view.transform.parent;
                Aim = new Ray(origin.TransformPoint(heightOffset + right.aimRayPose.Position.ToVector3()),
                    origin.TransformDirection(right.aimRayPose.Orientation.ToQuat() * Vector3.forward));
            }
#endif
        }

        private void ResetGestures() { cast.Reset(); leftArmed = false; }
        private void OnApplicationFocus(bool value) { focused = value; ResetGestures(); }
        private void OnApplicationPause(bool value) { paused = value; ResetGestures(); }
        private void OnDisable() { Ready = false; CastPressed = WardHeld = false; ResetGestures(); }
        private void OnDestroy() { Application.onBeforeRender -= UpdateHead; }
    }
}
