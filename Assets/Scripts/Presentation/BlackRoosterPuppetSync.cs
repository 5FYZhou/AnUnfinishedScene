using Unfinished.Logic;
using Unfinished.Presentation.Root;
using UnityEngine;

namespace Unfinished.Presentation
{
    public sealed class BlackRoosterPuppetSync : MonoBehaviour, ISceneRoot, IRenderTicked
    {
        public int Order => SceneOrder.World + 1;

        [SerializeField] private BlackRooster rooster;
        [SerializeField] private CreatShadow shadow;
        [SerializeField] private Renderer paperPuppet;
        [SerializeField] private Renderer[] framePuppets;
        [SerializeField] private Texture2D frameAtlas;
        [SerializeField] private bool mirrorPaper = true;
        [SerializeField] private float atlasScaleMultiplier = 1f;

        private const string AtlasPath = "Sprite/Level03_Duel/BlackRooster_4x4";
        private const string DefaultPuppetName = "BG3_07_Rooster";
        private const string AtlasPrefix = "BlackRooster_4x4_";
        private const int Columns = 4;
        private const int Rows = 4;
        private const float PlaneSize = 10f;

        private SpriteRenderer _roosterSr;
        private Material _runtimeMaterial;
        private Vector3 _puppetBaseScale;
        private Vector3[] _frameBaseScales;
        private Plane _puppetPlane;
        private Vector4 _polySt;
        private string _lastSpriteName;
        private int _resolvedFrame;
        private int _appliedFrame = -1;
        private bool _appliedMirror;
        private float _lightToPuppet;
        private float _lightToCurtain;
        private float _magnification = 1f;
        private Vector2 _atlasPuppetScale;
        private bool _attached;
        private bool _planeValid;

        private void OnEnable() => GameRoot.Instance.RegisterSceneRoot(this);

        private void OnDisable() => GameRoot.Instance.UnregisterSceneRoot(this);

        public void Attach()
        {
            if (_attached) return;
            _attached = true;

            if (rooster == null) rooster = FindFirstObjectByType<BlackRooster>();
            if (shadow == null) shadow = FindFirstObjectByType<CreatShadow>();
            if (rooster != null) _roosterSr = rooster.GetComponent<SpriteRenderer>();

            if (paperPuppet == null)
            {
                GameObject go = GameObject.Find(DefaultPuppetName);
                if (go != null) paperPuppet = go.GetComponentInChildren<Renderer>(true);
            }
            if (frameAtlas == null) frameAtlas = Resources.Load<Texture2D>(AtlasPath);

            if (shadow == null || shadow.spotLight == null || shadow.curtain == null)
                return;

            Renderer primary = paperPuppet;
            if (framePuppets != null && framePuppets.Length > 0)
            {
                _frameBaseScales = new Vector3[framePuppets.Length];
                for (int i = 0; i < framePuppets.Length; i++)
                {
                    if (framePuppets[i] == null) continue;
                    _frameBaseScales[i] = framePuppets[i].transform.localScale;
                    if (primary == null) primary = framePuppets[i];
                }
            }
            else if (paperPuppet != null)
            {
                _puppetBaseScale = paperPuppet.transform.localScale;
                _runtimeMaterial = paperPuppet.material;
            }

            if (primary == null) return;

            Vector3 lightPos = shadow.spotLight.transform.position;
            Vector3 normal = (shadow.curtain.transform.position - lightPos).normalized;
            _puppetPlane = new Plane(normal, primary.transform.position);
            _lightToPuppet = Vector3.Dot(primary.transform.position - lightPos, normal);
            _lightToCurtain = Vector3.Dot(shadow.curtain.transform.position - lightPos, normal);
            _planeValid = _lightToPuppet > 0.01f && _lightToCurtain > _lightToPuppet;
            _magnification = _planeValid ? _lightToCurtain / _lightToPuppet : 1f;
            _atlasPuppetScale = new Vector2(_puppetBaseScale.x, _puppetBaseScale.z);
            UpdateAtlasScale();
        }

        private void UpdateAtlasScale()
        {
            if (_frameBaseScales != null || _roosterSr == null || _roosterSr.sprite == null || !_planeValid)
                return;

            Vector2 shadowSize = _roosterSr.sprite.bounds.size;
            _atlasPuppetScale = new Vector2(
                shadowSize.x / _magnification / PlaneSize * atlasScaleMultiplier,
                shadowSize.y / _magnification / PlaneSize * atlasScaleMultiplier
            );
        }

        public void RenderTick(float deltaTime, in InputSnapshot input)
        {
            if (!_attached || shadow == null || shadow.spotLight == null) return;

            bool roosterVisible = _roosterSr != null && _roosterSr.enabled;
            ResolveFrame(roosterVisible ? _roosterSr.sprite : null);
            Renderer puppet = SelectPuppet(_resolvedFrame, ResolveMirror());
            if (puppet == null) return;

            if (roosterVisible && rooster != null && _planeValid)
            {
                Vector3 lightPos = shadow.spotLight.transform.position;
                Vector3 dir = (rooster.transform.position - lightPos).normalized;
                Ray ray = new Ray(lightPos, dir);
                if (_puppetPlane.Raycast(ray, out float enter))
                    puppet.transform.position = ray.GetPoint(enter);
            }

            UpdateAtlasScale();
            ApplyScale(puppet, _resolvedFrame);
        }

        private bool ResolveMirror()
        {
            float sx = rooster != null ? rooster.transform.localScale.x : 1f;
            bool facesRight = rooster != null && (rooster.spriteFacesLeft ? sx < 0f : sx > 0f);
            return mirrorPaper ? !facesRight : facesRight;
        }

        private void ResolveFrame(Sprite sprite)
        {
            string name = sprite != null ? sprite.name : string.Empty;
            if (name == _lastSpriteName) return;
            _lastSpriteName = name;

            int frame = 0;
            if (name.StartsWith(AtlasPrefix, System.StringComparison.Ordinal))
            {
                if (int.TryParse(name.Substring(AtlasPrefix.Length), out int index))
                    frame = Mathf.Clamp(index, 0, Columns * Rows - 1);
            }
            else
            {
                int sep = name.IndexOf('_');
                if (sep > 0)
                {
                    string type = name.Substring(0, sep);
                    int row = type == "Walk" ? 0 : type == "Run" ? 1 : type == "Attack" ? 2 : type == "Fall" ? 3 : -1;
                    int p = sep + 1;
                    if (row >= 0 && p + 1 < name.Length && char.IsDigit(name[p]) && char.IsDigit(name[p + 1]))
                    {
                        int num = (name[p] - '0') * 10 + (name[p + 1] - '0');
                        frame = row * Columns + Mathf.Clamp(num - 1, 0, Columns - 1);
                    }
                }
            }

            _resolvedFrame = frame;
        }

        private Renderer SelectPuppet(int frame, bool mirror)
        {
            if (framePuppets != null && framePuppets.Length > 0)
            {
                for (int i = 0; i < framePuppets.Length; i++)
                {
                    if (framePuppets[i] == null) continue;
                    bool active = i == frame;
                    if (framePuppets[i].gameObject.activeSelf != active)
                        framePuppets[i].gameObject.SetActive(active);
                }
                return frame < framePuppets.Length ? framePuppets[frame] : null;
            }

            if (paperPuppet == null || frameAtlas == null || _runtimeMaterial == null) return paperPuppet;

            if (frame != _appliedFrame || mirror != _appliedMirror)
            {
                int col = frame % Columns;
                int row = frame / Columns;
                float uScale = mirror ? -1f / Columns : 1f / Columns;
                float uOffset = mirror ? (col + 1) / (float)Columns : col / (float)Columns;
                _polySt = new Vector4(uScale, 1f / Rows, uOffset, 1f - (row + 1) / (float)Rows);
                _runtimeMaterial.SetTexture("_poly", frameAtlas);
                _runtimeMaterial.SetVector("_poly_ST", _polySt);
                _appliedFrame = frame;
                _appliedMirror = mirror;
            }
            return paperPuppet;
        }

        private void ApplyScale(Renderer puppet, int frame)
        {
            Vector3 scale;
            if (_frameBaseScales != null && frame < _frameBaseScales.Length)
                scale = _frameBaseScales[frame];
            else
                scale = new Vector3(_atlasPuppetScale.x, 1f, _atlasPuppetScale.y);

            puppet.transform.localScale = new Vector3(Mathf.Abs(scale.x), scale.y, scale.z);
        }
    }
}
