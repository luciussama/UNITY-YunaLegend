using NUnit.Framework;
using UnityEngine;
using YunaLegend.FlowerHouse.Core;
using YunaLegend.FlowerHouse.Runtime;

namespace YunaLegend.FlowerHouse.Tests
{
    /// <summary>
    /// Limite de enquadramento do voo da fada (Sérgio, 2026-12-20): a
    /// Nanda nunca sai da janela visível da câmera — por mais longe que
    /// ela voe, o limite do voo é o enquadramento da fase, nos dois modos.
    /// Runtime projeta o viewport ortográfico (tilt de 55 graus, ortho
    /// 4,35 paisagem / 5,15 retrato) no plano de voo da fada e limita a
    /// posição dela via ApplyExternalFairyPosition.
    /// </summary>
    [TestFixture]
    public sealed class FlowerHouseCameraFramingTests
    {
        private const float LandscapeOrtho = 4.35f;
        private const float PortraitOrtho = 5.15f;
        private const float LandscapeAspect = 16f / 9f;
        private const float PortraitAspect = 9f / 16f;

        // Espelha HerdingPhaseManager.ComputeDesiredCameraPosition:
        // camera a 16 m do foco, pitch de 55 graus.
        private static Vector3 CameraPositionForFocus(float focusX, float focusZ)
        {
            const float dist = 16.0f;
            float pitchRad = 55f * Mathf.Deg2Rad;
            return new Vector3(
                focusX,
                Mathf.Sin(pitchRad) * dist,
                focusZ - Mathf.Cos(pitchRad) * dist);
        }

        private static Quaternion CameraTilt => Quaternion.Euler(55f, 0f, 0f);

        // --- (a) Core: ApplyExternalFairyPosition respeita o layout ---

        [Test]
        public void ApplyExternalFairyPosition_ClampsToLayoutBoundsWithFairyRadiusMargin()
        {
            FlowerHouseLayout layout = FlowerHouseLayout.CreateDefault();
            var sim = new FlowerHouseSimulation(layout);

            sim.ApplyExternalFairyPosition(1000f, 1000f);
            Assert.That(sim.FairyX, Is.EqualTo(layout.MaxX - FlowerHouseSimulation.FairyRadius).Within(0.0001f));
            Assert.That(sim.FairyZ, Is.EqualTo(layout.MaxZ - FlowerHouseSimulation.FairyRadius).Within(0.0001f));

            sim.ApplyExternalFairyPosition(-1000f, -1000f);
            Assert.That(sim.FairyX, Is.EqualTo(layout.MinX + FlowerHouseSimulation.FairyRadius).Within(0.0001f));
            Assert.That(sim.FairyZ, Is.EqualTo(layout.MinZ + FlowerHouseSimulation.FairyRadius).Within(0.0001f));
        }

        [Test]
        public void ApplyExternalFairyPosition_InsideLayout_KeepsPositionAltitudeAndFacing()
        {
            var sim = new FlowerHouseSimulation(FlowerHouseLayout.CreateDefault());
            float startY = sim.FairyY;

            sim.ApplyExternalFairyPosition(3f, 10f);

            Assert.That(sim.FairyX, Is.EqualTo(3f).Within(0.0001f));
            Assert.That(sim.FairyZ, Is.EqualTo(10f).Within(0.0001f));
            Assert.That(sim.FairyY, Is.EqualTo(startY).Within(0.0001f),
                "O limite de enquadramento nao altera a altitude.");
            Assert.That(sim.FairyFacingX, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(sim.FairyFacingZ, Is.EqualTo(1f).Within(0.0001f),
                "O limite de enquadramento nao altera a direcao do olhar.");
        }

        // --- (b) Retangulo visivel: geometria do tilt de 55 graus ---

        [Test]
        public void VisibleGroundRect_Landscape_MatchesOrthoWindowProjectedOnFlightPlane()
        {
            FlowerHouseVisibleGroundRect rect = FlowerHouseCameraFraming.ComputeVisibleGroundRect(
                CameraPositionForFocus(0f, 0f), CameraTilt, LandscapeOrtho, LandscapeAspect, planeY: 1f);

            Assert.That(rect.IsValid, Is.True);
            // Largura ortografica nao deforma com o tilt: 2 * 4,35 * 16/9.
            Assert.That(rect.Width, Is.EqualTo(15.467f).Within(0.05f));
            // Profundidade alongada pelo tilt: 2 * 4,35 / sin(55 graus).
            Assert.That(rect.Depth, Is.EqualTo(10.621f).Within(0.05f));
            Assert.That(rect.CenterX, Is.EqualTo(0f).Within(0.05f));
            // O raio central atinge y=0 no foco (z=0) e y=1 um pouco ao sul.
            Assert.That(rect.CenterZ, Is.EqualTo(-0.700f).Within(0.05f));

            Assert.That(rect.MinX, Is.LessThan(0f));
            Assert.That(rect.MaxX, Is.GreaterThan(0f));
            Assert.That(rect.MinZ, Is.LessThan(rect.CenterZ));
            Assert.That(rect.MaxZ, Is.GreaterThan(rect.CenterZ));

            // Pontos a 20 m do centro estao fora da janela visivel.
            Assert.That(rect.MaxX, Is.LessThan(20f));
            Assert.That(rect.MinX, Is.GreaterThan(-20f));
            Assert.That(rect.MaxZ, Is.LessThan(rect.CenterZ + 20f));
            Assert.That(rect.MinZ, Is.GreaterThan(rect.CenterZ - 20f));
        }

        [Test]
        public void VisibleGroundRect_Portrait_NarrowerAndDeeper()
        {
            FlowerHouseVisibleGroundRect rect = FlowerHouseCameraFraming.ComputeVisibleGroundRect(
                CameraPositionForFocus(0f, 0f), CameraTilt, PortraitOrtho, PortraitAspect, planeY: 1f);

            Assert.That(rect.IsValid, Is.True);
            Assert.That(rect.Width, Is.EqualTo(5.794f).Within(0.05f));
            Assert.That(rect.Depth, Is.EqualTo(12.574f).Within(0.05f));
        }

        [Test]
        public void VisibleGroundRect_TopDown_DepthEqualsOrthoHeight()
        {
            FlowerHouseVisibleGroundRect rect = FlowerHouseCameraFraming.ComputeVisibleGroundRect(
                new Vector3(0f, 16f, 0f), Quaternion.Euler(90f, 0f, 0f), LandscapeOrtho, LandscapeAspect, planeY: 0f);

            Assert.That(rect.IsValid, Is.True);
            Assert.That(rect.Width, Is.EqualTo(15.467f).Within(0.05f));
            Assert.That(rect.Depth, Is.EqualTo(8.70f).Within(0.05f),
                "Vista de cima: profundidade = 2 * orthoSize, sem alongamento.");
            Assert.That(rect.CenterZ, Is.EqualTo(0f).Within(0.05f));
        }

        // --- (c) Parallax ortografico: plano mais alto desloca o retangulo ---

        [Test]
        public void VisibleGroundRect_HigherPlane_ShiftsRectSouthTowardCamera()
        {
            Vector3 camPos = CameraPositionForFocus(0f, 0f);
            FlowerHouseVisibleGroundRect low = FlowerHouseCameraFraming.ComputeVisibleGroundRect(
                camPos, CameraTilt, LandscapeOrtho, LandscapeAspect, planeY: FlowerHouseSimulation.FairyMinY);
            FlowerHouseVisibleGroundRect high = FlowerHouseCameraFraming.ComputeVisibleGroundRect(
                camPos, CameraTilt, LandscapeOrtho, LandscapeAspect, planeY: FlowerHouseSimulation.FairyMaxY);

            Assert.That(low.IsValid, Is.True);
            Assert.That(high.IsValid, Is.True);
            Assert.That(high.CenterZ, Is.LessThan(low.CenterZ),
                "Plano de voo mais alto: o retangulo visivel anda para o sul (lado da camera).");
            // Deslocamento = -(2,85 - 0,95) / tan(55 graus).
            Assert.That(high.CenterZ - low.CenterZ, Is.EqualTo(-1.330f).Within(0.05f));
            // Projecao ortografica so translada: largura e profundidade iguais.
            Assert.That(high.Width, Is.EqualTo(low.Width).Within(0.001f));
            Assert.That(high.Depth, Is.EqualTo(low.Depth).Within(0.001f));
            Assert.That(high.CenterX, Is.EqualTo(low.CenterX).Within(0.001f));
        }

        [Test]
        public void VisibleGroundRect_CameraNotLookingDown_ReturnsInvalidRect()
        {
            Vector3 camPos = CameraPositionForFocus(0f, 0f);

            FlowerHouseVisibleGroundRect level = FlowerHouseCameraFraming.ComputeVisibleGroundRect(
                camPos, Quaternion.Euler(0f, 0f, 0f), LandscapeOrtho, LandscapeAspect, planeY: 1f);
            Assert.That(level.IsValid, Is.False, "Camera nivelada: forward.y = 0, projecao degenera.");

            FlowerHouseVisibleGroundRect up = FlowerHouseCameraFraming.ComputeVisibleGroundRect(
                camPos, Quaternion.Euler(-55f, 0f, 0f), LandscapeOrtho, LandscapeAspect, planeY: 1f);
            Assert.That(up.IsValid, Is.False, "Camera olhando para cima nao enxerga o plano.");

            FlowerHouseVisibleGroundRect planeAboveCamera = FlowerHouseCameraFraming.ComputeVisibleGroundRect(
                camPos, CameraTilt, LandscapeOrtho, LandscapeAspect, planeY: 20f);
            Assert.That(planeAboveCamera.IsValid, Is.False, "Plano acima da camera fica atras dela.");
        }

        // --- (d) Clamp: ponto fora volta para a borda com margem ---

        [Test]
        public void TryClampToRect_OutsidePoint_ReturnsToShrunkBorder()
        {
            FlowerHouseVisibleGroundRect rect = FlowerHouseCameraFraming.ComputeVisibleGroundRect(
                CameraPositionForFocus(0f, 0f), CameraTilt, LandscapeOrtho, LandscapeAspect, planeY: 1f);
            float margin = FlowerHouseSimulation.FairyRadius + 0.25f;

            bool westChanged = FlowerHouseCameraFraming.TryClampToRect(
                rect, margin, rect.MinX - 5f, rect.CenterZ, out float westX, out float westZ);
            Assert.That(westChanged, Is.True);
            Assert.That(westX, Is.EqualTo(rect.MinX + margin).Within(0.0001f));
            Assert.That(westZ, Is.EqualTo(rect.CenterZ).Within(0.0001f));

            bool cornerChanged = FlowerHouseCameraFraming.TryClampToRect(
                rect, margin, rect.MaxX + 5f, rect.MaxZ + 5f, out float cornerX, out float cornerZ);
            Assert.That(cornerChanged, Is.True);
            Assert.That(cornerX, Is.EqualTo(rect.MaxX - margin).Within(0.0001f));
            Assert.That(cornerZ, Is.EqualTo(rect.MaxZ - margin).Within(0.0001f));

            bool southChanged = FlowerHouseCameraFraming.TryClampToRect(
                rect, margin, rect.CenterX, rect.MinZ - 5f, out float southX, out float southZ);
            Assert.That(southChanged, Is.True);
            Assert.That(southX, Is.EqualTo(rect.CenterX).Within(0.0001f));
            Assert.That(southZ, Is.EqualTo(rect.MinZ + margin).Within(0.0001f));
        }

        [Test]
        public void TryClampToRect_InsidePoint_StaysUntouched()
        {
            FlowerHouseVisibleGroundRect rect = FlowerHouseCameraFraming.ComputeVisibleGroundRect(
                CameraPositionForFocus(0f, 0f), CameraTilt, LandscapeOrtho, LandscapeAspect, planeY: 1f);
            float margin = FlowerHouseSimulation.FairyRadius + 0.25f;

            bool changed = FlowerHouseCameraFraming.TryClampToRect(
                rect, margin, rect.CenterX, rect.CenterZ, out float x, out float z);

            Assert.That(changed, Is.False);
            Assert.That(x, Is.EqualTo(rect.CenterX).Within(0.0001f));
            Assert.That(z, Is.EqualTo(rect.CenterZ).Within(0.0001f));
        }

        [Test]
        public void TryClampToRect_InvalidRect_NeverClamps()
        {
            FlowerHouseVisibleGroundRect invalid = FlowerHouseCameraFraming.ComputeVisibleGroundRect(
                CameraPositionForFocus(0f, 0f), Quaternion.Euler(0f, 0f, 0f), LandscapeOrtho, LandscapeAspect, planeY: 1f);
            Assert.That(invalid.IsValid, Is.False);

            bool changed = FlowerHouseCameraFraming.TryClampToRect(
                invalid, 0.57f, 100f, -100f, out float x, out float z);

            Assert.That(changed, Is.False, "Retangulo invalido e ignorado pelo chamador.");
            Assert.That(x, Is.EqualTo(100f).Within(0.0001f));
            Assert.That(z, Is.EqualTo(-100f).Within(0.0001f));
        }

        [Test]
        public void TryClampToRect_MarginLargerThanRect_CollapsesToCenter()
        {
            FlowerHouseVisibleGroundRect tiny = FlowerHouseCameraFraming.ComputeVisibleGroundRect(
                CameraPositionForFocus(0f, 0f), CameraTilt, 0.1f, 1f, planeY: 1f);
            Assert.That(tiny.IsValid, Is.True);
            Assert.That(tiny.Width, Is.LessThan(0.57f * 2f));

            bool changed = FlowerHouseCameraFraming.TryClampToRect(
                tiny, 0.57f, 5f, 5f, out float x, out float z);

            Assert.That(changed, Is.True);
            Assert.That(x, Is.EqualTo(tiny.CenterX).Within(0.0001f));
            Assert.That(z, Is.EqualTo(tiny.CenterZ).Within(0.0001f));
        }

        // --- Composicao helper + Core, como o HerdingPhaseManager faz ---

        [Test]
        public void FairyBeyondFrame_IsPulledBackInsideVisibleWindow()
        {
            var sim = new FlowerHouseSimulation(FlowerHouseLayout.CreateDefault());

            // Yuna em (0,10); a fada tenta voar para (12,10), perto da borda
            // leste do layout. O foco da camera e lerp(Yuna, fada, 0,20):
            // (2,4; 10,55) com o +0,55 de ComputeDesiredCameraPosition.
            float focusX = Mathf.Lerp(0f, 12f, 0.20f);
            float focusZ = Mathf.Lerp(10f, 10f, 0.20f) + 0.55f;
            FlowerHouseVisibleGroundRect rect = FlowerHouseCameraFraming.ComputeVisibleGroundRect(
                CameraPositionForFocus(focusX, focusZ), CameraTilt, LandscapeOrtho, LandscapeAspect, sim.FairyY);
            Assert.That(rect.IsValid, Is.True);

            float margin = FlowerHouseSimulation.FairyRadius + 0.25f;
            bool changed = FlowerHouseCameraFraming.TryClampToRect(
                rect, margin, 12f, 10f, out float clampedX, out float clampedZ);
            Assert.That(changed, Is.True, "A 12 m a fada esta fora da janela visivel.");
            Assert.That(clampedX, Is.EqualTo(rect.MaxX - margin).Within(0.0001f));
            Assert.That(clampedZ, Is.EqualTo(10f).Within(0.0001f));

            sim.ApplyExternalFairyPosition(clampedX, clampedZ);
            Assert.That(sim.FairyX, Is.EqualTo(clampedX).Within(0.0001f));
            Assert.That(sim.FairyX, Is.LessThanOrEqualTo(rect.MaxX - margin + 0.0001f),
                "Apos o limite, a fada esta dentro do enquadramento com margem.");
            Assert.That(sim.FairyX, Is.GreaterThan(9f),
                "Ela para na borda do quadro, nao e puxada para perto da Yuna.");
        }
    }
}
