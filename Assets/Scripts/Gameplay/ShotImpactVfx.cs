using UnityEngine;

namespace Shoot.Gameplay
{
    public enum ImpactSurface
    {
        Dirt,
        Stone,
        Wood,
        Flesh
    }

    /// <summary>
    /// 命中点的一次性粒子反馈。全部程序化生成，不依赖外部美术资源：
    /// 一张运行时画出的柔边圆点贴图，配合按表面类型切换的颜色、数量与抛洒力度。
    /// </summary>
    public static class ShotImpactVfx
    {
        struct BurstSettings
        {
            public Color color;
            public int count;
            public float speed;
            public float size;
            public float life;
            public float gravity;
        }

        static Material s_material;
        static Texture2D s_texture;

        /// <summary>按碰撞体所属对象的名字归类表面。树石由场景构建器命名，改动时同步这里。</summary>
        public static ImpactSurface Classify(Collider collider)
        {
            if (collider == null)
                return ImpactSurface.Dirt;

            if (collider.GetComponentInParent<Prey>() != null)
                return ImpactSurface.Flesh;

            Transform node = collider.transform;
            for (int depth = 0; depth < 6 && node != null; depth++, node = node.parent)
            {
                string name = node.name;

                if (name.Contains("Tree") || name.Contains("Trunk") ||
                    name.Contains("Crown") || name.Contains("Branch") || name.Contains("Bush"))
                    return ImpactSurface.Wood;

                if (name.Contains("Rock") || name.Contains("Stone"))
                    return ImpactSurface.Stone;

                if (name.Contains("Terrain") || name.Contains("Ground"))
                    return ImpactSurface.Dirt;
            }

            return ImpactSurface.Dirt;
        }

        public static void Spawn(Vector3 point, Vector3 normal, ImpactSurface surface, bool heavy)
        {
            BurstSettings settings = SettingsFor(surface);
            int count = Mathf.RoundToInt(settings.count * (heavy ? 1.5f : 1f));

            var host = new GameObject("ShotImpact");
            host.transform.position = point;
            host.transform.rotation = Quaternion.LookRotation(
                normal.sqrMagnitude > 0.0001f ? normal : Vector3.up);

            var particles = host.AddComponent<ParticleSystem>();

            // ParticleSystem 一挂上就自动开始播放，此时改 duration 会触发断言，
            // 先彻底停下来再配置模块
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = particles.main;
            main.duration = 0.1f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(settings.life * 0.65f, settings.life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(settings.speed * 0.45f, settings.speed);
            main.startSize = new ParticleSystem.MinMaxCurve(settings.size * 0.55f, settings.size);
            main.startColor = settings.color;
            main.gravityModifier = settings.gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            // 用 Emit 精确控制这一次爆发，不依赖自动发射时序
            var emission = particles.emission;
            emission.enabled = false;

            var shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 34f;
            shape.radius = 0.02f;

            var renderer = host.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.material = SharedMaterial;

            // Stop 之后系统处于停止态，必须先 Play 才能让 Emit 出来的粒子参与模拟
            particles.Play();
            particles.Emit(count);

            Object.Destroy(host, settings.life + 0.6f);
        }

        static BurstSettings SettingsFor(ImpactSurface surface)
        {
            switch (surface)
            {
                case ImpactSurface.Stone:
                    return new BurstSettings
                    {
                        color = new Color(0.85f, 0.85f, 0.87f),
                        count = 16,
                        speed = 4.6f,
                        size = 0.5f,
                        life = 0.6f,
                        gravity = 1.6f
                    };

                case ImpactSurface.Wood:
                    return new BurstSettings
                    {
                        color = new Color(0.56f, 0.39f, 0.21f),
                        // 树林最近也在 58m 外，粒子要比近景表面更大才看得见
                        count = 20,
                        speed = 5f,
                        size = 0.9f,
                        life = 0.7f,
                        gravity = 1.2f
                    };

                case ImpactSurface.Flesh:
                    return new BurstSettings
                    {
                        color = new Color(0.62f, 0.1f, 0.1f),
                        count = 20,
                        speed = 3.2f,
                        size = 0.55f,
                        life = 0.75f,
                        gravity = 0.9f
                    };

                default:
                    return new BurstSettings
                    {
                        color = new Color(0.7f, 0.62f, 0.45f),
                        count = 18,
                        speed = 3.4f,
                        size = 0.6f,
                        life = 0.8f,
                        gravity = 1.1f
                    };
            }
        }

        static Material SharedMaterial
        {
            get
            {
                if (s_material != null)
                    return s_material;

                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null)
                    shader = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
                if (shader == null)
                    shader = Shader.Find("Unlit/Transparent");

                s_material = new Material(shader)
                {
                    name = "ShotImpactVfx",
                    mainTexture = SoftDot
                };
                return s_material;
            }
        }

        static Texture2D SoftDot
        {
            get
            {
                if (s_texture != null)
                    return s_texture;

                const int size = 32;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    name = "ShotImpactVfx_Dot",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };

                var pixels = new Color32[size * size];
                float center = (size - 1) * 0.5f;

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x - center) / center;
                        float dy = (y - center) / center;
                        float falloff = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                        // 平方让中心更实、边缘更柔，远看像一小团烟
                        float alpha = falloff * falloff;
                        pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                    }
                }

                texture.SetPixels32(pixels);
                texture.Apply();
                s_texture = texture;
                return s_texture;
            }
        }
    }
}
