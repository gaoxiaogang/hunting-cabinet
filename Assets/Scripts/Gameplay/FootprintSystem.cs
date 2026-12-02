using System.Collections.Generic;
using UnityEngine;

namespace Shoot.Gameplay
{
    /// <summary>
    /// 雪原专用的脚印系统：猎物每走一段距离就在雪面留下一个脚印，约 22 秒淡出。
    /// 存在的价值不是装饰——雾和白色背景让目标很难找，脚印把"雪"变成线索。
    /// 场景里没有这个组件时（森林/迁徙），Prey 不会留下任何痕迹。
    /// </summary>
    public class FootprintSystem : MonoBehaviour
    {
        const int PoolSize = 220;
        const float Lifetime = 22f;
        const float FadeTime = 4f;

        public static FootprintSystem Active { get; private set; }

        [SerializeField] Material footprintMaterial;
        [SerializeField] float groundOffset = 0.02f;

        readonly List<MeshRenderer> pool = new List<MeshRenderer>();
        readonly List<float> bornAt = new List<float>();
        readonly List<MaterialPropertyBlock> blocks = new List<MaterialPropertyBlock>();
        int cursor;

        static readonly int ColorId = Shader.PropertyToID("_Color");

        void Awake()
        {
            Active = this;

            var mesh = BuildQuadMesh();
            for (int i = 0; i < PoolSize; i++)
            {
                var print = new GameObject("Print_" + i, typeof(MeshFilter), typeof(MeshRenderer));
                print.transform.SetParent(transform, false);
                print.GetComponent<MeshFilter>().sharedMesh = mesh;

                var renderer = print.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = footprintMaterial;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                print.SetActive(false);

                pool.Add(renderer);
                bornAt.Add(-999f);
                blocks.Add(new MaterialPropertyBlock());
            }
        }

        void OnDestroy()
        {
            if (Active == this)
                Active = null;
        }

        /// <summary>落一个脚印。size 由物种体型决定，direction 只用水平朝向。</summary>
        public void Drop(Vector3 position, Vector3 direction, float size, float darkness)
        {
            int index = cursor;
            cursor = (cursor + 1) % PoolSize;

            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f)
                direction = Vector3.forward;

            var print = pool[index];
            print.transform.position = position + Vector3.up * groundOffset;
            print.transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            print.transform.localScale = new Vector3(size, 1f, size);
            print.gameObject.SetActive(true);
            bornAt[index] = Time.time;

            var block = blocks[index];
            block.SetColor(ColorId, new Color(0.12f, 0.16f, 0.22f, darkness));
            print.SetPropertyBlock(block);
        }

        void Update()
        {
            float now = Time.time;
            for (int i = 0; i < pool.Count; i++)
            {
                if (!pool[i].gameObject.activeSelf)
                    continue;

                float age = now - bornAt[i];
                if (age > Lifetime)
                {
                    pool[i].gameObject.SetActive(false);
                    continue;
                }

                if (age < Lifetime - FadeTime)
                    continue;

                // 最后几秒淡出，避免脚印突然消失
                float k = 1f - (age - (Lifetime - FadeTime)) / FadeTime;
                var block = blocks[i];
                block.SetColor(ColorId, new Color(0.12f, 0.16f, 0.22f, 0.55f * Mathf.Clamp01(k)));
                pool[i].SetPropertyBlock(block);
            }
        }

        static Mesh BuildQuadMesh()
        {
            var mesh = new Mesh { name = "FootprintQuad" };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, 0f, -0.5f),
                new Vector3(0.5f, 0f, -0.5f),
                new Vector3(-0.5f, 0f, 0.5f),
                new Vector3(0.5f, 0f, 0.5f)
            };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(0f, 1f), new Vector2(1f, 1f)
            };
            mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
