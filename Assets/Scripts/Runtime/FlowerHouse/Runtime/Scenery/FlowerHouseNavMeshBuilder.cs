using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using YunaLegend.FlowerHouse.Core;

namespace YunaLegend.FlowerHouse.Runtime
{
    /// <summary>
    /// Builds a runtime XZ-plane Unity NavMeshData directly from FlowerHouseLayout so Yuna's NavMeshAgent
    /// navigates cleanly around rustic tables, shelves, and flower beds in both Editor and WebGL builds.
    /// </summary>
    public sealed class FlowerHouseNavMeshBuilder
    {
        private NavMeshData _navMeshData;
        private NavMeshDataInstance _navMeshInstance;

        public bool Build(FlowerHouseLayout layout)
        {
            Dispose();

            var sources = new List<NavMeshBuildSource>();

            // 1. Walkable conservatory floor plane (XZ)
            float width = layout.MaxX - layout.MinX;
            float depth = layout.MaxZ - layout.MinZ;
            float centerX = (layout.MinX + layout.MaxX) * 0.5f;
            float centerZ = (layout.MinZ + layout.MaxZ) * 0.5f;

            sources.Add(new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box,
                transform = Matrix4x4.TRS(new Vector3(centerX, -0.25f, centerZ), Quaternion.identity, Vector3.one),
                size = new Vector3(width, 0.5f, depth),
                area = 0 // Walkable
            });

            // 2. Non-walkable furniture, shelves, and planter islands (NavMesh area 1 = Not Walkable).
            // NavMeshBuilder already erodes walkable area by agentRadius, so avoid double-inflating obstacle boxes.
            for (int i = 0; i < layout.Obstacles.Count; i++)
            {
                FlowerHouseObstacleSpec obs = layout.Obstacles[i];
                sources.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Box,
                    transform = Matrix4x4.TRS(new Vector3(obs.CenterX, obs.Height * 0.5f, obs.CenterZ), Quaternion.identity, Vector3.one),
                    size = new Vector3(obs.HalfWidth * 2f, obs.Height, obs.HalfDepth * 2f),
                    area = 1 // Not Walkable
                });
            }

            NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
            // Erosão igual ao raio da Yuna (ver NavMeshAgentRadius no
            // Core): os corredores estreitos do jardim (pinch, slot dos
            // bancos, canais médios) precisam de cada centímetro para a
            // malha manter tiras navegáveis de >= 3 voxels.
            settings.agentRadius = FlowerHouseSimulation.NavMeshAgentRadius;
            settings.agentHeight = 1.25f;
            settings.agentSlope = 35f;
            settings.agentClimb = 0.25f;
            settings.overrideVoxelSize = true;
            settings.voxelSize = 0.12f;

            var bounds = new Bounds(
                new Vector3(centerX, 2f, centerZ),
                new Vector3(width + 4f, 8f, depth + 4f));

            _navMeshData = NavMeshBuilder.BuildNavMeshData(
                settings,
                sources,
                bounds,
                Vector3.zero,
                Quaternion.identity);

            if (_navMeshData != null)
            {
                _navMeshInstance = NavMesh.AddNavMeshData(_navMeshData);
                return _navMeshInstance.valid;
            }

            return false;
        }

        public void Dispose()
        {
            if (_navMeshInstance.valid)
            {
                NavMesh.RemoveNavMeshData(_navMeshInstance);
                _navMeshInstance = default;
            }

            if (_navMeshData != null)
            {
                if (Application.isPlaying) Object.Destroy(_navMeshData);
                else Object.DestroyImmediate(_navMeshData);
                _navMeshData = null;
            }
        }
    }
}
