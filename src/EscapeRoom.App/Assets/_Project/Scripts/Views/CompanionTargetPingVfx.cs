using UnityEngine;

namespace EscapeRoom.App.Views
{
    /// <summary>
    /// Hiệu ứng Ping 3D cột sáng hologram Cyber-Cyan khi người chơi bấm [H] hỏi K.A.I:
    /// Đánh dấu trực quan vị trí trạm khóa, thẻ từ hoặc cửa thoát hiểm mục tiêu và tự tắt sau thời gian ngắn.
    /// </summary>
    public class CompanionTargetPingVfx : MonoBehaviour
    {
        private GameObject _root;
        private Transform _beamTransform;
        private Transform _ringTransform;
        private Light _beaconLight;
        private Material _beamMat;
        private Material _ringMat;
        private float _remainingSeconds;
        private string _targetEntityId = string.Empty;

        public string ActiveTargetEntityId => _remainingSeconds > 0f ? _targetEntityId : string.Empty;

        public void ShowPing(Vector3 worldPos, string entityId, Color? pingColor = null, float durationSeconds = 7.5f)
        {
            EnsureBuilt();
            _targetEntityId = entityId ?? string.Empty;
            _remainingSeconds = Mathf.Max(1.5f, durationSeconds);

            Color col = pingColor ?? new Color(0.13f, 0.88f, 0.96f, 1f);
            if (_beamMat != null)
            {
                Color beamCol = new Color(col.r, col.g, col.b, 0.28f);
                _beamMat.color = beamCol;
                if (_beamMat.HasProperty("_BaseColor")) _beamMat.SetColor("_BaseColor", beamCol);
            }

            if (_ringMat != null)
            {
                Color ringCol = new Color(col.r, col.g, col.b, 0.72f);
                _ringMat.color = ringCol;
                if (_ringMat.HasProperty("_BaseColor")) _ringMat.SetColor("_BaseColor", ringCol);
            }

            if (_beaconLight != null)
            {
                _beaconLight.color = col;
                _beaconLight.intensity = 3.2f;
            }

            _root.transform.position = worldPos;
            _root.SetActive(true);
        }

        public void ClearPingIfTarget(string entityId)
        {
            if (_remainingSeconds <= 0f || string.IsNullOrEmpty(entityId))
            {
                return;
            }

            if (string.Equals(_targetEntityId, entityId, System.StringComparison.OrdinalIgnoreCase))
            {
                ClearPing();
            }
        }

        public void ClearPing()
        {
            _remainingSeconds = 0f;
            _targetEntityId = string.Empty;
            if (_root != null)
            {
                _root.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (_beamMat != null)
            {
                Destroy(_beamMat);
                _beamMat = null;
            }

            if (_ringMat != null)
            {
                Destroy(_ringMat);
                _ringMat = null;
            }
        }

        private void Update()
        {
            if (_remainingSeconds <= 0f || _root == null || !_root.activeSelf)
            {
                return;
            }

            _remainingSeconds -= Time.deltaTime;
            if (_remainingSeconds <= 0f)
            {
                ClearPing();
                return;
            }

            float t = Time.unscaledTime;
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 5.2f);
            float fade = Mathf.Clamp01(_remainingSeconds / 1.2f);

            if (_ringTransform != null)
            {
                float s = Mathf.Lerp(0.85f, 1.45f, pulse);
                _ringTransform.localScale = new Vector3(s, 0.025f, s);
            }

            if (_beamTransform != null)
            {
                float bw = Mathf.Lerp(0.18f, 0.28f, pulse);
                _beamTransform.localScale = new Vector3(bw, 2.2f, bw);
            }

            if (_beaconLight != null)
            {
                _beaconLight.intensity = Mathf.Lerp(1.6f, 3.8f, pulse) * fade;
            }
        }

        private void EnsureBuilt()
        {
            if (_root != null)
            {
                return;
            }

            _root = new GameObject("KAI_TargetPing3D");
            _root.transform.SetParent(transform, false);

            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlitShader == null) unlitShader = Shader.Find("Unlit/Color");

            _beamMat = CreateTransparentMaterial(unlitShader, new Color(0.13f, 0.88f, 0.96f, 0.28f));
            _ringMat = CreateTransparentMaterial(unlitShader, new Color(0.13f, 0.88f, 0.96f, 0.72f));

            GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beam.name = "HologramBeam";
            beam.transform.SetParent(_root.transform, false);
            beam.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            beam.transform.localScale = new Vector3(0.24f, 2.2f, 0.24f);
            Collider beamCol = beam.GetComponent<Collider>();
            if (beamCol != null) Destroy(beamCol);
            Renderer beamRend = beam.GetComponent<Renderer>();
            if (beamRend != null && _beamMat != null) beamRend.sharedMaterial = _beamMat;
            _beamTransform = beam.transform;

            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "SonarRing";
            ring.transform.SetParent(_root.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            ring.transform.localScale = new Vector3(1.1f, 0.025f, 1.1f);
            Collider ringCol = ring.GetComponent<Collider>();
            if (ringCol != null) Destroy(ringCol);
            Renderer ringRend = ring.GetComponent<Renderer>();
            if (ringRend != null && _ringMat != null) ringRend.sharedMaterial = _ringMat;
            _ringTransform = ring.transform;

            GameObject lightGo = new GameObject("PingLight");
            lightGo.transform.SetParent(_root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            _beaconLight = lightGo.AddComponent<Light>();
            _beaconLight.type = LightType.Point;
            _beaconLight.range = 6.5f;
            _beaconLight.intensity = 3.2f;
            _beaconLight.shadows = LightShadows.None;

            _root.SetActive(false);
        }

        private static Material CreateTransparentMaterial(Shader shader, Color color)
        {
            if (shader == null)
            {
                return null;
            }

            Material mat = new Material(shader);
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = 3000;
            return mat;
        }
    }
}
