using UnityEngine;

namespace Shoot.Gameplay
{
    /// <summary>
    /// 夜猎图的眼睛反光：在头部骨骼旁挂两个始终面向相机的小面片。
    /// 由 NightDirector 在运行时添加，预制体本身不带这个组件，
    /// 所以其它地图（包括森林/雪原的同一批猎物）完全不受影响。
    /// </summary>
    public class PreyEyeGlow : MonoBehaviour
    {
        [SerializeField] float eyeSize = 0.34f;
        [SerializeField] float eyeSpacing = 0.17f;
        [SerializeField] float forwardOffset = 0.06f;

        Material material;
        Color color = new Color(1f, 0.86f, 0.58f);
        Transform leftEye;
        Transform rightEye;
        bool built;

        public void Configure(Material sharedMaterial, Color glowColor, float size)
        {
            material = sharedMaterial;
            color = glowColor;
            eyeSize = Mathf.Max(0.05f, size);
        }

        void Start()
        {
            BuildEyes();
        }

        void BuildEyes()
        {
            if (built || material == null)
                return;

            built = true;

            Transform anchor = FindHead();
            Vector3 anchorLocal = Vector3.zero;

            if (anchor == null)
            {
                // 没有头骨（低模兽群）时退回到包围盒顶部靠前的位置
                anchor = transform;
                var renderer = GetComponentInChildren<Renderer>();
                if (renderer != null)
                {
                    Bounds bounds = renderer.bounds;
                    anchorLocal = transform.InverseTransformPoint(
                        new Vector3(bounds.center.x, bounds.max.y * 0.92f, bounds.center.z + bounds.extents.z * 0.35f));
                }
                else
                {
                    anchorLocal = Vector3.up * 1f;
                }
            }

            // 鹿这类 FBX 的骨骼带 60 倍单位换算缩放，直接给 localScale 会得到几十米的光片。
            // 尺寸与偏移都先除以父级缩放，保证世界尺寸始终是 eyeSize。
            float scaleFactor = Mathf.Max(0.0001f,
                Mathf.Max(Mathf.Abs(anchor.lossyScale.x),
                    Mathf.Max(Mathf.Abs(anchor.lossyScale.y), Mathf.Abs(anchor.lossyScale.z))));
            float localSize = eyeSize / scaleFactor;
            Vector3 basePosition = anchorLocal / scaleFactor;
            Vector3 spacing = new Vector3(eyeSpacing * 0.5f, 0f, forwardOffset) / scaleFactor;

            leftEye = CreateEye(anchor, basePosition - spacing, localSize);
            rightEye = CreateEye(anchor, basePosition + spacing, localSize);
        }

        Transform FindHead()
        {
            foreach (Transform bone in GetComponentsInChildren<Transform>(true))
            {
                string name = bone.name;
                if (name.IndexOf("Head", System.StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                // 有些鸟模型有 HeadNub 这类末端骨，判定点不能用它
                if (name.IndexOf("Nub", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    continue;

                return bone;
            }

            return null;
        }

        Transform CreateEye(Transform parent, Vector3 localPosition, float localSize)
        {
            var eye = GameObject.CreatePrimitive(PrimitiveType.Quad);
            eye.name = "EyeGlow";
            Destroy(eye.GetComponent<Collider>());
            eye.transform.SetParent(parent, false);
            eye.transform.localPosition = localPosition;
            eye.transform.localScale = Vector3.one * localSize;

            var renderer = eye.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            // 同一个材质按物种换颜色，避免每个颜色都生成一份材质
            var block = new MaterialPropertyBlock();
            block.SetColor("_Color", color);
            renderer.SetPropertyBlock(block);

            return eye.transform;
        }

        void LateUpdate()
        {
            if (!built)
            {
                BuildEyes();
                return;
            }

            var camera = Camera.main;
            if (camera == null)
                return;

            // 公告牌：始终正对相机，远看就是两个稳定的亮点
            if (leftEye != null)
                leftEye.rotation = camera.transform.rotation;

            if (rightEye != null)
                rightEye.rotation = camera.transform.rotation;
        }

        void OnDestroy()
        {
            if (leftEye != null) Destroy(leftEye.gameObject);
            if (rightEye != null) Destroy(rightEye.gameObject);
        }
    }
}
