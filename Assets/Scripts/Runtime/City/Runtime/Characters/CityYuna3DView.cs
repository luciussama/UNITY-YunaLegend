using UnityEngine;
using YunaLegend.City.Core;

namespace YunaLegend.City.Runtime
{
    /// <summary>
    /// Stylized 3D model of 5-year-old Yuna matching Assets/Art/City/References/yuna-5anos-ref.png:
    /// curly brown pigtails with red bows, crimson-red sleeveless double-button ruffled dress,
    /// rose-pink Mary Jane strap shoes, and sky-blue "Fome de ouvido" earmuffs.
    /// </summary>
    public sealed class CityYuna3DView
    {
        private readonly Transform _root;
        private readonly Transform _bodyPivot;
        private readonly Transform _headPivot;
        private readonly Transform _leftArmPivot;
        private readonly Transform _rightArmPivot;
        private readonly Transform _leftLegPivot;
        private readonly Transform _rightLegPivot;
        private readonly Transform _leftPigtail;
        private readonly Transform _rightPigtail;
        private readonly Transform _earmuffsRoot;
        private readonly Material _earmuffGlowMat;
        private readonly Light _personalLight;
        private readonly Material _footHaloMat;

        private float _earmuffBlend;

        public Transform Root => _root;

        public CityYuna3DView(Transform parent)
        {
            _root = new GameObject("Yuna_5Anos_3D").transform;
            _root.SetParent(parent, false);

            // Materials faithfully matching yuna-5anos-ref.png
            Material skinMat = CityMeshAssets.CreateLitMaterial(new Color(0.96f, 0.78f, 0.64f, 1f), smoothness: 0.25f);
            Material hairMat = CityMeshAssets.CreateLitMaterial(new Color(0.32f, 0.20f, 0.14f, 1f), smoothness: 0.22f);
            Material dressMat = CityMeshAssets.CreateLitMaterial(
                new Color(0.84f, 0.14f, 0.16f, 1f),
                smoothness: 0.20f,
                emission: new Color(0.14f, 0.02f, 0.02f, 1f));
            Material bowMat = CityMeshAssets.CreateLitMaterial(new Color(0.90f, 0.16f, 0.18f, 1f), smoothness: 0.30f);
            Material shoeMat = CityMeshAssets.CreateLitMaterial(new Color(0.90f, 0.50f, 0.58f, 1f), smoothness: 0.32f);
            Material eyeMat = CityMeshAssets.CreateLitMaterial(new Color(0.20f, 0.12f, 0.08f, 1f), smoothness: 0.75f);
            Material cheekMat = CityMeshAssets.CreateLitMaterial(new Color(0.95f, 0.62f, 0.58f, 1f), smoothness: 0.15f);
            Material earmuffBandMat = CityMeshAssets.CreateLitMaterial(new Color(0.45f, 0.76f, 0.96f, 1f), smoothness: 0.45f);
            _earmuffGlowMat = CityMeshAssets.CreateLitMaterial(
                new Color(0.55f, 0.86f, 1.0f, 1f),
                smoothness: 0.45f,
                emission: new Color(0.24f, 0.68f, 0.95f, 1f));

            // Subtle readability halo at Yuna's feet (crucial for Diablo isometric night view)
            _footHaloMat = CityMeshAssets.CreateTransparentMaterial(new Color(0.45f, 0.82f, 1.0f, 0.28f));
            CityMeshAssets.CreateMeshPart(
                "FootHalo",
                _root,
                CityMeshAssets.Cylinder,
                _footHaloMat,
                new Vector3(0f, 0.04f, 0f),
                new Vector3(1.15f, 0.015f, 1.15f),
                castShadows: false);

            _bodyPivot = new GameObject("BodyPivot").transform;
            _bodyPivot.SetParent(_root, false);
            _bodyPivot.localScale = Vector3.one * 1.18f;

            // --- Legs & Rose-Pink Mary Jane Shoes ---
            _leftLegPivot = CreateLeg("LeftLeg", -0.14f, skinMat, shoeMat);
            _rightLegPivot = CreateLeg("RightLeg", 0.14f, skinMat, shoeMat);

            // --- Crimson-Red Sleeveless Double-Button Ruffled Dress ---
            // Tapered flared ruffled skirt (layered spheres/cones so top-down view looks like a flared dress, not a flat cylinder!)
            CityMeshAssets.CreateMeshPart(
                "DressSkirtFlounce",
                _bodyPivot,
                CityMeshAssets.Sphere,
                dressMat,
                new Vector3(0f, 0.48f, 0f),
                new Vector3(0.74f, 0.46f, 0.70f));
            CityMeshAssets.CreateMeshPart(
                "DressSkirtMid",
                _bodyPivot,
                CityMeshAssets.Sphere,
                dressMat,
                new Vector3(0f, 0.72f, 0f),
                new Vector3(0.54f, 0.36f, 0.50f));
            // Fitted crimson bodice
            CityMeshAssets.CreateMeshPart(
                "DressBodice",
                _bodyPivot,
                CityMeshAssets.Capsule,
                dressMat,
                new Vector3(0f, 0.96f, 0f),
                new Vector3(0.38f, 0.24f, 0.32f));
            // Sleeveless shoulder straps
            CityMeshAssets.CreateMeshPart("StrapL", _bodyPivot, CityMeshAssets.Cube, bowMat, new Vector3(-0.13f, 1.13f, 0f), new Vector3(0.06f, 0.12f, 0.18f));
            CityMeshAssets.CreateMeshPart("StrapR", _bodyPivot, CityMeshAssets.Cube, bowMat, new Vector3(0.13f, 1.13f, 0f), new Vector3(0.06f, 0.12f, 0.18f));
            // Double row of crimson buttons on bodice front
            for (int r = 0; r < 3; r++)
            {
                float by = 0.85f + r * 0.085f;
                CityMeshAssets.CreateMeshPart("BtnL_" + r, _bodyPivot, CityMeshAssets.Sphere, bowMat, new Vector3(-0.08f, by, 0.17f), Vector3.one * 0.042f);
                CityMeshAssets.CreateMeshPart("BtnR_" + r, _bodyPivot, CityMeshAssets.Sphere, bowMat, new Vector3(0.08f, by, 0.17f), Vector3.one * 0.042f);
            }

            // --- Arms ---
            _leftArmPivot = CreateArm("LeftArm", -0.26f, skinMat);
            _rightArmPivot = CreateArm("RightArm", 0.26f, skinMat);

            // --- Head + Hair + Twin Curly Pigtails + Red Bows ---
            _headPivot = new GameObject("HeadPivot").transform;
            _headPivot.SetParent(_bodyPivot, false);
            _headPivot.localPosition = new Vector3(0f, 1.24f, 0f);

            // Neck & Head
            CityMeshAssets.CreateMeshPart("Neck", _headPivot, CityMeshAssets.Cylinder, skinMat, new Vector3(0f, -0.02f, 0f), new Vector3(0.14f, 0.08f, 0.14f));
            CityMeshAssets.CreateMeshPart("Head", _headPivot, CityMeshAssets.Sphere, skinMat, new Vector3(0f, 0.20f, 0f), new Vector3(0.48f, 0.46f, 0.45f));

            // Eyes & Rosy Cheeks (facing +Z)
            CityMeshAssets.CreateMeshPart("EyeL", _headPivot, CityMeshAssets.Sphere, eyeMat, new Vector3(-0.10f, 0.21f, 0.20f), new Vector3(0.065f, 0.08f, 0.04f), castShadows: false);
            CityMeshAssets.CreateMeshPart("EyeR", _headPivot, CityMeshAssets.Sphere, eyeMat, new Vector3(0.10f, 0.21f, 0.20f), new Vector3(0.065f, 0.08f, 0.04f), castShadows: false);
            CityMeshAssets.CreateMeshPart("CheekL", _headPivot, CityMeshAssets.Sphere, cheekMat, new Vector3(-0.15f, 0.14f, 0.18f), new Vector3(0.07f, 0.045f, 0.03f), castShadows: false);
            CityMeshAssets.CreateMeshPart("CheekR", _headPivot, CityMeshAssets.Sphere, cheekMat, new Vector3(0.15f, 0.14f, 0.18f), new Vector3(0.07f, 0.045f, 0.03f), castShadows: false);

            // Brown hair crown & bangs
            CityMeshAssets.CreateMeshPart("HairCrown", _headPivot, CityMeshAssets.Sphere, hairMat, new Vector3(0f, 0.25f, -0.04f), new Vector3(0.52f, 0.46f, 0.48f));
            CityMeshAssets.CreateMeshPart("HairBangs", _headPivot, CityMeshAssets.Sphere, hairMat, new Vector3(0f, 0.34f, 0.13f), new Vector3(0.42f, 0.18f, 0.22f));

            // Twin Curly Brown Pigtails + Red Ribbon Bows
            _leftPigtail = CreatePigtail("LeftPigtail", -1f, hairMat, bowMat);
            _rightPigtail = CreatePigtail("RightPigtail", 1f, hairMat, bowMat);

            // --- Sky-Blue "Fome de ouvido" Earmuffs ---
            _earmuffsRoot = new GameObject("FomeDeOuvido").transform;
            _earmuffsRoot.SetParent(_headPivot, false);

            // Prominent sky-blue headband arc + plush glowing earcups readable from isometric camera
            CityMeshAssets.CreateMeshPart("BandTop", _earmuffsRoot, CityMeshAssets.Cube, earmuffBandMat, new Vector3(0f, 0.52f, 0f), new Vector3(0.54f, 0.09f, 0.12f));
            CityMeshAssets.CreateMeshPart("BandSideL", _earmuffsRoot, CityMeshAssets.Cube, earmuffBandMat, new Vector3(-0.30f, 0.36f, 0f), new Vector3(0.09f, 0.32f, 0.12f));
            CityMeshAssets.CreateMeshPart("BandSideR", _earmuffsRoot, CityMeshAssets.Cube, earmuffBandMat, new Vector3(0.30f, 0.36f, 0f), new Vector3(0.09f, 0.32f, 0.12f));
            CityMeshAssets.CreateMeshPart("CupL", _earmuffsRoot, CityMeshAssets.Sphere, _earmuffGlowMat, new Vector3(-0.34f, 0.20f, 0f), new Vector3(0.20f, 0.28f, 0.28f));
            CityMeshAssets.CreateMeshPart("CupR", _earmuffsRoot, CityMeshAssets.Sphere, _earmuffGlowMat, new Vector3(0.34f, 0.20f, 0f), new Vector3(0.20f, 0.28f, 0.28f));

            // Soft personal light so Yuna is warmly readable in nocturnal streets
            var lightGo = new GameObject("YunaPersonalLight");
            lightGo.transform.SetParent(_root, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.9f, -0.3f);
            _personalLight = lightGo.AddComponent<Light>();
            _personalLight.type = LightType.Point;
            _personalLight.color = new Color(1.0f, 0.90f, 0.80f);
            _personalLight.intensity = 3.2f;
            _personalLight.range = 6.5f;
            _personalLight.shadows = LightShadows.None;
        }

        public void Sync(CityRun run, float dt)
        {
            float targetY = run.Catalog.IsOnSidewalkOrPlaza(run.PlayerX, run.PlayerZ) ? 0.11f : 0f;
            float currentY = Mathf.MoveTowards(_root.position.y, targetY, dt * 1.8f);
            _root.position = new Vector3(run.PlayerX, currentY, run.PlayerZ);

            Vector3 facing = new Vector3(run.FacingX, 0f, run.FacingZ);
            if (facing.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(facing.normalized, Vector3.up);
                _root.rotation = Quaternion.Slerp(_root.rotation, targetRot, Mathf.Clamp01(dt * 14f));
            }

            // Alternating 180-degree stride + gentle bob
            float strideMag = Mathf.Clamp01(run.Speed / CityRun.BaseMoveSpeed);
            float swing = Mathf.Sin(run.WalkCycle) * 32f * strideMag;
            float bob = Mathf.Abs(Mathf.Sin(run.WalkCycle)) * 0.06f * strideMag;

            _bodyPivot.localPosition = new Vector3(0f, bob, 0f);
            _leftLegPivot.localRotation = Quaternion.Euler(swing, 0f, 0f);
            _rightLegPivot.localRotation = Quaternion.Euler(-swing, 0f, 0f);

            // Secondary hair pigtail bounce
            float pigtailBounce = Mathf.Sin(run.WalkCycle * 2f) * 8f * strideMag;
            _leftPigtail.localRotation = Quaternion.Euler(0f, 0f, 14f + pigtailBounce);
            _rightPigtail.localRotation = Quaternion.Euler(0f, 0f, -14f - pigtailBounce);

            // Earmuff position: on ears when active, resting around neck when off or lowered in ending
            bool onEars = run.IsEarmuffActive && !(run.Phase == CityPhase.Ending && run.Ending.EarmuffsLowered);
            _earmuffBlend = Mathf.MoveTowards(_earmuffBlend, onEars ? 1f : 0f, dt * 6.5f);

            _earmuffsRoot.localPosition = Vector3.Lerp(new Vector3(0f, -0.26f, 0.06f), Vector3.zero, _earmuffBlend);
            _earmuffsRoot.localRotation = Quaternion.Euler(Mathf.Lerp(55f, 0f, _earmuffBlend), 0f, 0f);
            _earmuffsRoot.localScale = Vector3.Lerp(Vector3.one * 0.86f, Vector3.one, _earmuffBlend);

            // Arms: hands over ears when overwhelmed, otherwise natural counter-swing
            if (run.Phase == CityPhase.OverwhelmedPause)
            {
                _leftArmPivot.localRotation = Quaternion.Euler(-135f, 0f, 22f);
                _rightArmPivot.localRotation = Quaternion.Euler(-135f, 0f, -22f);
                _headPivot.localRotation = Quaternion.Euler(14f, Mathf.Sin(run.ElapsedSeconds * 10f) * 8f, 0f);
            }
            else
            {
                _leftArmPivot.localRotation = Quaternion.Euler(-swing * 0.8f, 0f, 10f);
                _rightArmPivot.localRotation = Quaternion.Euler(swing * 0.8f, 0f, -10f);
                _headPivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(run.WalkCycle) * 3f * strideMag);
            }

            // Glow shifts from warm amber-red to serene cerulean-blue when "Fome de ouvido" is active
            Color glowColor = Color.Lerp(
                new Color(1.0f, 0.82f, 0.72f),
                new Color(0.42f, 0.86f, 1.0f),
                _earmuffBlend);
            _personalLight.color = glowColor;
            _personalLight.intensity = Mathf.Lerp(3.2f, 5.4f, _earmuffBlend);

            Color cupEm = Color.Lerp(
                new Color(0.10f, 0.30f, 0.50f),
                new Color(0.35f, 0.88f, 1.0f) * 1.8f,
                _earmuffBlend);
            if (_earmuffGlowMat.HasProperty("_EmissionColor"))
            {
                _earmuffGlowMat.SetColor("_EmissionColor", cupEm);
            }

            Color haloColor = Color.Lerp(
                new Color(0.95f, 0.45f, 0.35f, 0.25f + run.Overload * 0.22f),
                new Color(0.38f, 0.85f, 1.0f, 0.48f),
                _earmuffBlend);
            if (_footHaloMat.HasProperty("_BaseColor")) _footHaloMat.SetColor("_BaseColor", haloColor);
            if (_footHaloMat.HasProperty("_Color")) _footHaloMat.SetColor("_Color", haloColor);
        }

        private Transform CreateLeg(string name, float xOffset, Material skinMat, Material shoeMat)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(_bodyPivot, false);
            pivot.localPosition = new Vector3(xOffset, 0.42f, 0f);

            CityMeshAssets.CreateMeshPart("Calf", pivot, CityMeshAssets.Capsule, skinMat, new Vector3(0f, -0.18f, 0f), new Vector3(0.12f, 0.18f, 0.12f));
            CityMeshAssets.CreateMeshPart("MaryJaneShoe", pivot, CityMeshAssets.Sphere, shoeMat, new Vector3(0f, -0.36f, 0.05f), new Vector3(0.15f, 0.11f, 0.22f));
            return pivot;
        }

        private Transform CreateArm(string name, float xOffset, Material skinMat)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(_bodyPivot, false);
            pivot.localPosition = new Vector3(xOffset, 1.08f, 0f);

            CityMeshAssets.CreateMeshPart("Arm", pivot, CityMeshAssets.Capsule, skinMat, new Vector3(0f, -0.19f, 0f), new Vector3(0.10f, 0.20f, 0.10f));
            return pivot;
        }

        private Transform CreatePigtail(string name, float sideSign, Material hairMat, Material bowMat)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(_headPivot, false);
            pivot.localPosition = new Vector3(sideSign * 0.27f, 0.34f, -0.04f);

            // Bold crimson-red ribbon bow clearly visible from 3/4 overhead view
            CityMeshAssets.CreateMeshPart("BowL", pivot, CityMeshAssets.Sphere, bowMat, new Vector3(sideSign * 0.02f, 0.09f, 0.09f), new Vector3(0.16f, 0.13f, 0.14f));
            CityMeshAssets.CreateMeshPart("BowR", pivot, CityMeshAssets.Sphere, bowMat, new Vector3(sideSign * 0.02f, 0.09f, -0.09f), new Vector3(0.16f, 0.13f, 0.14f));

            // Lush curly brown twin pigtails flaring outward like yuna-5anos-ref.png
            CityMeshAssets.CreateMeshPart("CurlUpper", pivot, CityMeshAssets.Sphere, hairMat, new Vector3(sideSign * 0.20f, -0.02f, -0.03f), new Vector3(0.32f, 0.30f, 0.28f));
            CityMeshAssets.CreateMeshPart("CurlLower", pivot, CityMeshAssets.Sphere, hairMat, new Vector3(sideSign * 0.30f, -0.20f, -0.05f), new Vector3(0.26f, 0.28f, 0.24f));
            return pivot;
        }
    }
}
