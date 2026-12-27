using HullcamVDS;
using System;
using System.Linq;
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;
using System.Reflection;

namespace JustReadTheInstructions
{
    public class HullCameraRenderer
    {
        private readonly MuMechModuleHullCamera _hullCamera;
        private readonly Camera[] _cameras = new Camera[4];
        private readonly CameraSynchronizer[] _synchronizers = new CameraSynchronizer[4];
        private Camera _mainFarPqsCamera;
        private readonly Dictionary<Light, CommandBuffer> _strippedRaymarchedBuffers = new Dictionary<Light, CommandBuffer>();

        private static Light _cachedScaledSunLight;

        public RenderTexture TargetTexture { get; private set; }
        public bool IsActive { get; private set; }
        public int InstanceId { get; }
        public string SoundKey { get; }

        public Transform ViewTransform
            => _cameras[NearCameraIndex] != null ? _cameras[NearCameraIndex].transform : null;

        public Vessel Vessel => _hullCamera.vessel;

        public const string TargetTexturePrefix = "JRTI_Target_";

        private const int NearCameraIndex = 0;
        private const int FarPqsCameraIndex = 1;
        private const int ScaledCameraIndex = 2;
        private const int GalaxyCameraIndex = 3;

        private bool _deferredApplied;
        private bool _tufxApplied;
        private bool _eveApplied;
        private bool _parallaxApplied;
        private bool _fireflyApplied;
        private bool _scattererApplied;
        private bool _farPqsReady;

        private DockingCameraOverlay _dockingOverlay;
        private readonly StockAeroFX _aeroFX;
        private readonly VGFXFeed _groundFx;
        private readonly CameraPan _pan;
        private Transform _ownPartModel;
        private readonly List<Renderer> _ownPartRenderers = new List<Renderer>();
        private readonly List<Renderer> _hiddenRenderers = new List<Renderer>();
        private CameraTrack _track;
        private float _framingDegreeMetres = DefaultFramingDegreeMetres;
        private float _trackDistance;

        private const float DefaultFramingDegreeMetres = 20f * 1000f;
        private const float ZoomDoublingsPerSecond = 1f;
        private const float AutoZoomSharpness = 4f;

        public HullCameraRenderer(MuMechModuleHullCamera hullCamera)
        {
            _hullCamera = hullCamera ?? throw new ArgumentNullException(nameof(hullCamera));
            InstanceId = GetStableId(hullCamera);
            SoundKey = CameraSoundMemory.KeyOf(hullCamera.part.persistentId, GetCameraIndex(hullCamera));

            if (hullCamera.cameraFoVMax > 0f)
                hullCamera.cameraFoV = hullCamera.cameraFoVMax;

            _pan = CameraPan.TryCreate(hullCamera);

            InitializeRenderTexture();
            SetupCameras();

            _dockingOverlay = new DockingCameraOverlay(_hullCamera.vessel, TargetTexture, InstanceId);
            if (StockAeroFX.IsAvailable) _aeroFX = new StockAeroFX(InstanceId);
            if (VGFXIntegration.IsAvailable) _groundFx = new VGFXFeed(InstanceId);

            IsActive = true;
        }

        public static int GetStableId(MuMechModuleHullCamera hullCamera)
        {
            var config = hullCamera.part.FindModuleImplementing<JRTICameraConfigModule>();
            return JRTICameraRuntime.ResolveId(hullCamera.part.persistentId, GetCameraIndex(hullCamera), config?.jrtiId ?? 0);
        }

        public static int GetCameraIndex(MuMechModuleHullCamera hullCamera)
            => GetPartCameras(hullCamera).IndexOf(hullCamera);

        public static string GetCameraName(MuMechModuleHullCamera hullCamera)
        {
            var config = hullCamera.part.FindModuleImplementing<JRTICameraConfigModule>();
            if (string.IsNullOrEmpty(config?.jrtiName))
                return hullCamera.cameraName;

            return GetPartCameras(hullCamera).Count > 1
                ? $"{config.jrtiName}.{hullCamera.cameraName}"
                : config.jrtiName;
        }

        private static List<MuMechModuleHullCamera> GetPartCameras(MuMechModuleHullCamera hullCamera)
            => hullCamera.part.FindModulesImplementing<MuMechModuleHullCamera>();

        private void InitializeRenderTexture()
        {
            TargetTexture = new RenderTexture(
                JRTISettings.RenderWidth,
                JRTISettings.RenderHeight,
                32,
                RenderTextureFormat.ARGB32
            )
            {
                name = TargetTexturePrefix + InstanceId,
                antiAliasing = (ScattererIntegration.IsAvailable || JRTISettings.AntiAliasing == 0) ? 1 : JRTISettings.AntiAliasing
            };

            TargetTexture.Create();
        }

        private void SetupCameras()
        {
            CreateCameras();

            JRTIStreamServer.Instance?.RegisterCamera(InstanceId, TargetTexture.width, TargetTexture.height);
            if (CameraSoundMemory.TryRecall(SoundKey, out var sound))
                JRTIStreamServer.Instance?.RestoreSoundSettings(InstanceId, sound);
            JRTIPerf.Register(InstanceId, GetDisplayName());

            Debug.Log($"[JRTI]: Cameras created for '{GetDisplayName()}'");
        }

        private void CreateCameras()
        {
            _ownPartModel = OwnPartModel();
            SetupNearCamera();
            SetupFarPqsCamera();
            SetupScaledCamera();
            SetupGalaxyCamera();
            LinkScattererScaledCamera();
        }

        private void LinkScattererScaledCamera()
        {
            var swap = _cameras[NearCameraIndex]?.GetComponent<ScattererCameraSwap>();
            if (swap != null)
                swap.ScaledCamera = _cameras[ScaledCameraIndex];
        }

        public void RebuildCameras()
        {
            DestroyCameras();
            CreateCameras();
            Debug.Log($"[JRTI]: Cameras rebuilt for '{GetDisplayName()}'");
        }

        private void SetupNearCamera()
        {
            var camObj = new GameObject("JRTI_Near_" + InstanceId);
            var camera = camObj.AddComponent<Camera>();

            var mainCam = Camera.allCameras.FirstOrDefault(c => c.name == "Camera 00");
            if (mainCam != null)
                camera.CopyFrom(mainCam);

            camera.useOcclusionCulling = false;
            camera.name = "JRTI_Near";

            camera.transform.parent = !string.IsNullOrEmpty(_hullCamera.cameraTransformName)
                ? _hullCamera.part.FindModelTransform(_hullCamera.cameraTransformName)
                : _hullCamera.part.transform;

            camera.transform.localRotation = Quaternion.LookRotation(
                _hullCamera.cameraForward,
                _hullCamera.cameraUp
            );
            camera.transform.localPosition = _hullCamera.cameraPosition;

            _pan?.AttachLens(camera.transform, camera.transform.parent,
                _hullCamera.cameraPosition, _hullCamera.cameraForward, _hullCamera.cameraUp);

            //camera.nearClipPlane = 0.07f; // TODO: Find proper near clip plane value
            // Basically, this current value causes an issue where the shading on the cameras is a bit
            // "off" looking. Still looking into it.
            camera.fieldOfView = _hullCamera.cameraFoV;
            camera.targetTexture = TargetTexture;
            camera.allowHDR = JRTISettings.UseHDR;
            camera.allowMSAA = !ScattererIntegration.IsAvailable;

            if (JRTISettings.EnableDeferred)
                DeferredIntegration.ApplyToCamera(camera, 15);

            if (JRTISettings.EnableTUFX)
                TUFXIntegration.ApplyToCamera(camera);

            if (JRTISettings.EnableEVE)
                EVEIntegration.ApplyToCamera(camera, mainCam, includeLocalEffects: true);

            if (JRTISettings.EnableParallax)
                ParallaxIntegration.ApplyToCamera(camera);

            if (JRTISettings.EnableFirefly)
                FireflyIntegration.ApplyToCamera(camera);

            if (JRTISettings.EnableScatterer)
                ScattererIntegration.ApplyToCamera(camera);

            _deferredApplied = JRTISettings.EnableDeferred;
            _tufxApplied = JRTISettings.EnableTUFX;
            _eveApplied = JRTISettings.EnableEVE;
            _parallaxApplied = JRTISettings.EnableParallax;
            _fireflyApplied = JRTISettings.EnableFirefly;
            _scattererApplied = JRTISettings.EnableScatterer;

            camObj.AddComponent<CanvasFix>();

            if (ScattererIntegration.IsAvailable)
                camObj.AddComponent<ScattererCameraSwap>();

            _cameras[NearCameraIndex] = camera;
            camera.enabled = false;
        }

        private void SetupFarPqsCamera()
        {
            // KSP keeps Camera 01 active for the OpenGL flight-camera stack. It is
            // disabled on backends that do not use the separate PQS pass.
            var mainFarPqsCam = FindCameraByName("Camera 01", logIfMissing: false);
            if (mainFarPqsCam == null || !mainFarPqsCam.enabled || !mainFarPqsCam.gameObject.activeInHierarchy)
                return;

            var nearCamera = _cameras[NearCameraIndex];
            if (nearCamera == null)
                return;

            var camObj = new GameObject("JRTI_FarPQS_" + InstanceId);
            var camera = camObj.AddComponent<Camera>();
            camera.CopyFrom(mainFarPqsCam);

            ConfigureFarPqsCamera(camera);

            if (JRTISettings.EnableDeferred)
                DeferredIntegration.ApplyToCamera(camera, 10);

            if (JRTISettings.EnableParallax)
                ParallaxIntegration.ApplyToCamera(camera);

            camObj.AddComponent<CanvasFix>();

            _cameras[FarPqsCameraIndex] = camera;
            camera.enabled = false;
        }

        private void ConfigureFarPqsCamera(Camera camera)
        {
            var nearCamera = _cameras[NearCameraIndex];
            if (camera == null || nearCamera == null)
                return;

            camera.useOcclusionCulling = false;
            camera.name = "JRTI_FarPQS";
            camera.transform.parent = nearCamera.transform.parent;
            camera.transform.localPosition = nearCamera.transform.localPosition;
            camera.transform.localRotation = nearCamera.transform.localRotation;
            camera.transform.localScale = nearCamera.transform.localScale;

            camera.fieldOfView = _hullCamera.cameraFoV;
            camera.targetTexture = TargetTexture;
            camera.allowHDR = JRTISettings.UseHDR;
            camera.allowMSAA = !ScattererIntegration.IsAvailable;
            camera.enabled = false;
        }

        private void SetupScaledCamera()
        {
            var camObj = new GameObject("JRTI_Scaled_" + InstanceId);
            var camera = camObj.AddComponent<Camera>();

            var mainScaledCam = FindCameraByName("Camera ScaledSpace");
            if (mainScaledCam != null)
            {
                camera.CopyFrom(mainScaledCam);
                camera.transform.parent = mainScaledCam.transform;
                camera.depth = mainScaledCam.depth - 0.5f;
            }

            camera.useOcclusionCulling = false;
            camera.name = "JRTI_Scaled";

            camera.transform.localRotation = Quaternion.identity;
            camera.transform.localPosition = Vector3.zero;
            camera.transform.localScale = Vector3.one;

            camera.fieldOfView = _hullCamera.cameraFoV;
            camera.targetTexture = TargetTexture;
            camera.allowHDR = JRTISettings.UseHDR;
            camera.allowMSAA = !ScattererIntegration.IsAvailable;

            if (JRTISettings.EnableDeferred)
                DeferredIntegration.ApplyToCamera(camera, 10);

            if (JRTISettings.EnableEVE)
                EVEIntegration.ApplyToCamera(camera, mainScaledCam, includeLocalEffects: false);

            if (JRTISettings.EnableScatterer)
                ScattererIntegration.ApplyToScaledCamera(camera);

            AddSynchronizer(camObj, ScaledCameraIndex);

            camObj.AddComponent<CanvasFix>();

            if (ScattererIntegration.IsAvailable)
                camObj.AddComponent<ScattererScaledCameraSwap>();

            _cameras[ScaledCameraIndex] = camera;
            camera.enabled = false;
        }

        private void SetupGalaxyCamera()
        {
            var camObj = new GameObject("JRTI_Galaxy_" + InstanceId);
            var camera = camObj.AddComponent<Camera>();

            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;

            var mainGalaxyCam = FindCameraByName("GalaxyCamera");
            if (mainGalaxyCam != null)
            {
                camera.CopyFrom(mainGalaxyCam);
                camera.transform.parent = mainGalaxyCam.transform;
            }

            camera.useOcclusionCulling = false;
            camera.name = "JRTI_Galaxy";

            camera.transform.localPosition = Vector3.zero;
            camera.transform.localRotation = Quaternion.identity;
            camera.transform.localScale = Vector3.one;

            camera.fieldOfView = _hullCamera.cameraFoV;
            camera.targetTexture = TargetTexture;
            camera.allowHDR = JRTISettings.UseHDR;
            camera.allowMSAA = !ScattererIntegration.IsAvailable;

            if (JRTISettings.EnableDeferred)
                DeferredIntegration.ApplyToCamera(camera, 10);

            AddSynchronizer(camObj, GalaxyCameraIndex, rotationOnly: true);

            camObj.AddComponent<CanvasFix>();

            _cameras[GalaxyCameraIndex] = camera;
            camera.enabled = false;
        }

        private void AddSynchronizer(GameObject camObj, int cameraIndex, bool rotationOnly = false)
        {
            var synchronizer = camObj.AddComponent<CameraSynchronizer>();
            synchronizer.SourceCamera = _cameras[NearCameraIndex];
            synchronizer.RotationOnly = rotationOnly;
            _synchronizers[cameraIndex] = synchronizer;
        }

        private Camera FindCameraByName(string cameraName, bool logIfMissing = true)
        {
            var camera = CameraLookup.FindActive(cameraName);
            if (camera == null && logIfMissing)
                Debug.LogWarning($"[JRTI]: Camera '{cameraName}' not found");
            return camera;
        }

        public void Render(bool capture, bool rephaseCapture)
        {
            if (!IsActive || _hullCamera == null) return;

            if (!TargetTexture.IsCreated()) TargetTexture.Create();

            SynchronizeFarPqsCamera();

            if (_parallaxApplied) RenderParallaxScatters();

            StripRaymarchedLightBuffers();

            bool filterActive = JRTISettings.EnableHullcamFilter && HullcamFilterIntegration.IsAvailable;
            if (filterActive)
                HullcamFilterIntegration.SyncToCamera(_cameras[NearCameraIndex], _hullCamera);

            bool unboosted = HullcamFilterIntegration.TryGetUnboostedAmbient(out var sceneAmbient);
            var ambient = unboosted ? FeedAmbient.Override(sceneAmbient) : default;

            HideFromFeed();
            try
            {
                RenderLayers(filterActive);
            }
            finally
            {
                ShowHiddenRenderers();
                if (unboosted)
                    FeedAmbient.Restore(ambient);
            }

            RestoreRaymarchedLightBuffers();

            if (_fireflyApplied) UpdateFireflyEffects();

            if (JRTISettings.EnableDockingOverlay && GetCameraMode() == CameraFilter.eCameraMode.DockingCam)
                _dockingOverlay.Render(TargetTexture);

            if (capture)
                JRTIStreamServer.Instance?.CaptureFrame(InstanceId, TargetTexture, rephaseCapture);
        }

        private Transform OwnPartModel()
        {
            var config = _hullCamera.part.FindModuleImplementing<JRTICameraConfigModule>();
            return config != null && config.hideOwnPart
                ? _hullCamera.part.partTransform.Find("model")
                : null;
        }

        private void HideFromFeed()
        {
            if (_ownPartModel != null)
            {
                _ownPartModel.GetComponentsInChildren(_ownPartRenderers);
                foreach (var renderer in _ownPartRenderers)
                    Hide(renderer);
            }

            if (!JRTISettings.ShowTrajectories)
                Hide(TrajectoriesIntegration.Line);
        }

        private void Hide(Renderer renderer)
        {
            if (renderer == null || renderer.forceRenderingOff) return;
            renderer.forceRenderingOff = true;
            _hiddenRenderers.Add(renderer);
        }

        private void ShowHiddenRenderers()
        {
            foreach (var renderer in _hiddenRenderers)
            {
                if (renderer != null)
                    renderer.forceRenderingOff = false;
            }
            _hiddenRenderers.Clear();
        }

        private void RenderLayers(bool filterActive)
        {
            for (int i = _cameras.Length - 1; i >= 0; i--)
            {
                if (i == FarPqsCameraIndex && !_farPqsReady)
                    continue;

                var camera = _cameras[i];
                if (camera == null) continue;
                camera.targetTexture = TargetTexture;
                if (_synchronizers[i] != null)
                    _synchronizers[i].ManualSync();

                GpuPerf.Mark(InstanceId, GpuSection.Near + i);
                if (i == NearCameraIndex)
                    RenderNear(camera, filterActive);
                else if (i == GalaxyCameraIndex)
                    GalaxySkyboxFade.Render(camera, _cameras[NearCameraIndex]);
                else
                    camera.Render();
            }

            GpuPerf.Mark(InstanceId, GpuSection.Finish);
            if (_aeroFX != null && JRTISettings.EnableStockAeroFX)
                _aeroFX.Render(_cameras[NearCameraIndex], TargetTexture);
        }

        private void RenderNear(Camera camera, bool filterActive)
        {
            bool groundFx = _groundFx != null && JRTISettings.EnableVGFX && _groundFx.Begin(camera);
            try
            {
                if (filterActive)
                    HullcamFilterIntegration.RenderWithFilter(camera);
                else
                    camera.Render();
            }
            finally
            {
                if (groundFx)
                    _groundFx.End();
            }
        }

        private void SynchronizeFarPqsCamera()
        {
            _farPqsReady = false;

            if (_mainFarPqsCamera == null)
                _mainFarPqsCamera = FindCameraByName("Camera 01", logIfMissing: false);

            var mainFarPqsCam = _mainFarPqsCamera;
            if (mainFarPqsCam == null || !mainFarPqsCam.isActiveAndEnabled)
                return;

            if (_cameras[FarPqsCameraIndex] == null)
            {
                SetupFarPqsCamera();
            }
            else
            {
                _cameras[FarPqsCameraIndex].CopyFrom(mainFarPqsCam);
                ConfigureFarPqsCamera(_cameras[FarPqsCameraIndex]);
            }

            _farPqsReady = _cameras[FarPqsCameraIndex] != null;
        }

        private void RenderParallaxScatters()
        {
            if (!JRTISettings.EnableParallax || !ParallaxIntegration.IsAvailable) return;
            var nearCamera = _cameras[NearCameraIndex];
            if (nearCamera != null)
                ParallaxIntegration.RenderToCamera(nearCamera);
        }

        private void UpdateFireflyEffects()
        {
            if (!FireflyIntegration.IsAvailable) return;
            var nearCamera = _cameras[NearCameraIndex];
            if (nearCamera != null)
                FireflyIntegration.UpdateForCamera(nearCamera, GetVessel());
        }

        private static Light GetScaledSunLight()
        {
            if (_cachedScaledSunLight != null) return _cachedScaledSunLight;
            var field = typeof(Sun).GetField("scaledSunLight",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            _cachedScaledSunLight = field?.GetValue(Sun.Instance) as Light;
            return _cachedScaledSunLight;
        }

        private void StripRaymarchedLightBuffers()
        {
            _strippedRaymarchedBuffers.Clear();
            var sunLight = GetScaledSunLight();
            if (sunLight == null) return;
            foreach (var buf in sunLight.GetCommandBuffers(LightEvent.AfterScreenspaceMask))
            {
                if (buf.name != "Composite Shadows") continue;
                _strippedRaymarchedBuffers[sunLight] = buf;
                sunLight.RemoveCommandBuffer(LightEvent.AfterScreenspaceMask, buf);
            }
        }

        private void RestoreRaymarchedLightBuffers()
        {
            foreach (var kvp in _strippedRaymarchedBuffers)
                kvp.Key.AddCommandBuffer(LightEvent.AfterScreenspaceMask, kvp.Value);
            _strippedRaymarchedBuffers.Clear();
        }

        public string GetDisplayName()
        {
            if (_hullCamera?.vessel == null)
                return "Unknown Camera";

            return $"{_hullCamera.vessel.GetDisplayName()}.{GetCameraName(_hullCamera)}";
        }

        public CameraFilter.eCameraMode GetCameraMode()
        {
            if (_hullCamera == null)
                return CameraFilter.eCameraMode.Normal;

            return (CameraFilter.eCameraMode)(_hullCamera?.cameraMode);
        }

        public Vessel GetVessel()
        {
            return _hullCamera?.vessel;
        }

        public bool IsValid()
        {
            return _hullCamera != null && _hullCamera.vessel != null && _hullCamera.vessel.loaded;
        }

        public float GetFOV() => _hullCamera?.cameraFoV ?? 0f;
        public float GetMinFOV() => _hullCamera?.cameraFoVMin ?? 0f;
        public float GetMaxFOV() => _hullCamera?.cameraFoVMax ?? 0f;

        internal FovRange AllowedFov => FovRange.Of(GetMinFOV(), GetMaxFOV(), JRTISettings.UnlockFov);

        internal void ApplyFovLimits() => SetFieldOfView(AllowedFov.Clamp(GetFOV()));

        public void SetFieldOfView(float fov)
        {
            if (_hullCamera != null)
                _hullCamera.cameraFoV = fov;

            foreach (var camera in _cameras)
            {
                if (camera != null)
                    camera.fieldOfView = fov;
            }
        }

        internal void UpdateAim(CameraAimControl control, float deltaTime)
        {
            control?.Publish(_pan);

            float yawRate = 0f, pitchRate = 0f, zoomRate = 0f;
            control?.GetRates(out yawRate, out pitchRate, out zoomRate);
            if (zoomRate != 0f)
                SetUserFieldOfView(CurrentFov * Mathf.Pow(2f, -zoomRate * ZoomDoublingsPerSecond * deltaTime));

            if (_pan == null) return;
            if (control != null)
            {
                if (control.TryTakeTarget(out var yaw, out var pitch))
                    _pan.PointAt(yaw, pitch);
                FollowTrack(control.Track, deltaTime);
            }
            _pan.Tick(deltaTime, yawRate, pitchRate);
        }

        public void SetUserFieldOfView(float fov)
        {
            fov = AllowedFov.Clamp(fov);
            SetFieldOfView(fov);
            if (_track != CameraTrack.Off && _trackDistance > 0f)
                _framingDegreeMetres = fov * _trackDistance;
        }

        private float CurrentFov => Mathf.Max(GetFOV(), FovRange.Narrowest);

        private float WidestFov => GetMaxFOV() > 0f ? GetMaxFOV() : FovRange.Widest;

        private void FollowTrack(CameraTrack track, float deltaTime)
        {
            if (track != _track)
            {
                _track = track;
                _framingDegreeMetres = DefaultFramingDegreeMetres;
                _trackDistance = 0f;
            }

            var target = CameraPan.TrackTarget(track, _hullCamera.vessel);
            var lens = ViewTransform;
            if (!target.HasValue || lens == null) return;

            _pan.AimAt(target.Value);
            _trackDistance = Mathf.Max(Vector3.Distance(lens.position, target.Value), 1f);
            float fov = Mathf.Clamp(_framingDegreeMetres / _trackDistance, AllowedFov.Min, WidestFov);
            float blend = 1f - Mathf.Exp(-AutoZoomSharpness * deltaTime);
            SetFieldOfView(Mathf.Exp(Mathf.Lerp(Mathf.Log(CurrentFov), Mathf.Log(fov), blend)));
        }

        public void UpdateVisualEffects()
        {
            UpdateIntegration(
                JRTISettings.EnableDeferred, ref _deferredApplied,
                cam => DeferredIntegration.ApplyToCamera(cam, cam.name.Contains("Near") ? 15 : 10),
                cam => DeferredIntegration.RemoveFromCamera(cam),
                "Deferred"
            );

            UpdateIntegration(
                JRTISettings.EnableTUFX, ref _tufxApplied,
                cam => { if (cam == _cameras[NearCameraIndex]) TUFXIntegration.ApplyToCamera(cam); },
                cam => TUFXIntegration.RemoveFromCamera(cam),
                "TUFX"
            );

            if (JRTISettings.EnableEVE && !_eveApplied)
            {
                var mainCam = Camera.allCameras.FirstOrDefault(c => c.name == "Camera 00");
                var scaledCam = FindCameraByName("Camera ScaledSpace");

                if (_cameras[NearCameraIndex] != null)
                    EVEIntegration.ApplyToCamera(_cameras[NearCameraIndex], mainCam, includeLocalEffects: true);
                if (_cameras[ScaledCameraIndex] != null)
                    EVEIntegration.ApplyToCamera(_cameras[ScaledCameraIndex], scaledCam, includeLocalEffects: false);

                _eveApplied = true;
                Debug.Log($"[JRTI]: Applied EVE to {GetDisplayName()}");
            }
            else if (!JRTISettings.EnableEVE && _eveApplied)
            {
                foreach (var camera in _cameras)
                {
                    if (camera != null)
                        EVEIntegration.RemoveFromCamera(camera);
                }
                _eveApplied = false;
                Debug.Log($"[JRTI]: Removed EVE from {GetDisplayName()}");
            }

            UpdateIntegration(
                JRTISettings.EnableParallax, ref _parallaxApplied,
                cam => ParallaxIntegration.ApplyToCamera(cam),
                cam => ParallaxIntegration.RemoveFromCamera(cam),
                "Parallax"
            );

            if (JRTISettings.EnableFirefly && !_fireflyApplied)
            {
                var nearCamera = _cameras[NearCameraIndex];
                if (nearCamera != null)
                    FireflyIntegration.ApplyToCamera(nearCamera);
                _fireflyApplied = true;
                Debug.Log($"[JRTI]: Applied Firefly to {GetDisplayName()}");
            }
            else if (!JRTISettings.EnableFirefly && _fireflyApplied)
            {
                var nearCamera = _cameras[NearCameraIndex];
                if (nearCamera != null)
                {
                    FireflyIntegration.RemoveFromCamera(nearCamera);
                    FireflyIntegration.CleanupCamera(nearCamera);
                }
                _fireflyApplied = false;
                Debug.Log($"[JRTI]: Removed Firefly from {GetDisplayName()}");
            }

            if (JRTISettings.EnableScatterer && !_scattererApplied)
            {
                if (_cameras[NearCameraIndex] != null)
                    ScattererIntegration.ApplyToCamera(_cameras[NearCameraIndex]);
                if (_cameras[ScaledCameraIndex] != null)
                    ScattererIntegration.ApplyToScaledCamera(_cameras[ScaledCameraIndex]);
                _scattererApplied = true;
                Debug.Log($"[JRTI]: Applied Scatterer to {GetDisplayName()}");
            }
            else if (!JRTISettings.EnableScatterer && _scattererApplied)
            {
                foreach (var camera in _cameras)
                {
                    if (camera != null)
                        ScattererIntegration.RemoveFromCamera(camera);
                }
                _scattererApplied = false;
                Debug.Log($"[JRTI]: Removed Scatterer from {GetDisplayName()}");
            }
        }

        private void UpdateIntegration(
            bool shouldEnable,
            ref bool isApplied,
            Action<Camera> apply,
            Action<Camera> remove,
            string name)
        {
            if (shouldEnable && !isApplied)
            {
                foreach (var camera in _cameras)
                {
                    if (camera != null)
                        apply(camera);
                }
                isApplied = true;
                Debug.Log($"[JRTI]: Applied {name} to {GetDisplayName()}");
            }
            else if (!shouldEnable && isApplied)
            {
                foreach (var camera in _cameras)
                {
                    if (camera != null)
                        remove(camera);
                }
                isApplied = false;
                Debug.Log($"[JRTI]: Removed {name} from {GetDisplayName()}");
            }
        }

        public void Dispose()
        {
            IsActive = false;

            JRTIStreamServer.Instance?.UnregisterCamera(InstanceId);
            JRTIPerf.Unregister(InstanceId);

            DestroyCameras();

            TargetTexture?.Release();
            TargetTexture = null;

            _dockingOverlay.Dispose();
            _aeroFX?.Dispose();
            _groundFx?.Dispose();

            Debug.Log($"[JRTI]: Disposed camera '{GetDisplayName()}'");
        }

        private void DestroyCameras()
        {
            for (int i = 0; i < _cameras.Length; i++)
            {
                var camera = _cameras[i];
                _cameras[i] = null;
                _synchronizers[i] = null;
                if (camera == null) continue;

                DeferredIntegration.RemoveFromCamera(camera);
                TUFXIntegration.RemoveFromCamera(camera);
                EVEIntegration.RemoveFromCamera(camera);
                ParallaxIntegration.RemoveFromCamera(camera);
                FireflyIntegration.RemoveFromCamera(camera);
                FireflyIntegration.CleanupCamera(camera);
                ScattererIntegration.RemoveFromCamera(camera);
                HullcamFilterIntegration.RemoveFromCamera(camera);

                if (camera.gameObject != null)
                    UnityEngine.Object.Destroy(camera.gameObject);
            }

            _mainFarPqsCamera = null;
            _farPqsReady = false;
        }

        public string GetDiagnosticInfo()
        {
            var info = $"=== {GetDisplayName()} ===\n";
            info += $"Instance ID: {InstanceId}\n";
            info += $"Active: {IsActive}\n";
            info += $"Valid: {IsValid()}\n";
            info += $"Depth buffer: {TargetTexture?.depth ?? 0} bits\n\n";

            foreach (var camera in _cameras)
            {
                if (camera != null)
                {
                    info += $"--- {camera.name} ---\n";
                    info += $"Enabled: {camera.enabled}\n";
                    info += $"FOV: {camera.fieldOfView}\n";
                    info += $"Clip planes: {camera.nearClipPlane} - {camera.farClipPlane}\n";
                    info += $"allowMSAA: {camera.allowMSAA}\n";
                    info += DeferredIntegration.GetDiagnosticInfo(camera);
                    info += TUFXIntegration.GetDiagnosticInfo(camera);
                    info += EVEIntegration.GetDiagnosticInfo(camera);
                    info += ParallaxIntegration.GetDiagnosticInfo(camera);
                    info += FireflyIntegration.GetDiagnosticInfo(camera);
                    info += ScattererIntegration.GetDiagnosticInfo(camera);
                    info += "\n";
                }
            }

            info += HullcamFilterIntegration.GetDiagnosticInfo(_cameras[NearCameraIndex]);
            if (_groundFx != null)
                info += $"Volumetric Ground FX: {(JRTISettings.EnableVGFX ? _groundFx.State : "off")}\n";
            return info;
        }
    }
}
