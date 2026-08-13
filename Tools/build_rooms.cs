using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace SceneBuilder
{
    class Program
    {
        static StringBuilder sb;

        static void Main()
        {
            var scenePath = @"e:\projects\Ducki-cs32-snapshot\Assets\Scenes\SampleScene.unity";
            var backupPath = scenePath + ".bak";

            File.Copy(scenePath, backupPath, true);
            Console.WriteLine("Backed up to " + backupPath);

            var text = File.ReadAllText(scenePath);

            // ── 1. MOVE CLAW MACHINE_ROOT ──────────────────────────────
            text = Regex.Replace(text,
                @"(target: \{fileID: 7311005521802103158, guid: 50dd2429ad75d5f459331a5a6b0b35e6, type: 3\}\r?\n      propertyPath: m_LocalPosition\.x\r?\n      value: )-20\.96",
                "${1}12");
            text = Regex.Replace(text,
                @"(target: \{fileID: 7311005521802103158, guid: 50dd2429ad75d5f459331a5a6b0b35e6, type: 3\}\r?\n      propertyPath: m_LocalPosition\.z\r?\n      value: )-12\.29",
                "${1}10");
            text = Regex.Replace(text,
                @"(target: \{fileID: 7311005521802103158, guid: 50dd2429ad75d5f459331a5a6b0b35e6, type: 3\}\r?\n      propertyPath: m_LocalRotation\.w\r?\n      value: )1",
                "${1}0.7071068");
            text = Regex.Replace(text,
                @"(target: \{fileID: 7311005521802103158, guid: 50dd2429ad75d5f459331a5a6b0b35e6, type: 3\}\r?\n      propertyPath: m_LocalRotation\.y\r?\n      value: )0",
                "${1}-0.7071068");
            text = Regex.Replace(text,
                @"(target: \{fileID: 7311005521802103158, guid: 50dd2429ad75d5f459331a5a6b0b35e6, type: 3\}\r?\n      propertyPath: m_LocalEulerAnglesHint\.y\r?\n      value: )0",
                "${1}-90");
            Console.WriteLine("Claw Machine_root moved to (12,0,10) rot Y=-90");

            // ── 2. ADD MINIGAMEENTRANCE TO HOST[NPC] ───────────────────
            // Add component ref to GO 856975806
            var oldComp = "  - component: {fileID: 856975809}\r\n  m_Layer: 0\r\n  m_Name: 'Host[NPC]'";
            var newComp = "  - component: {fileID: 856975809}\r\n  - component: {fileID: 880000330}\r\n  m_Layer: 0\r\n  m_Name: 'Host[NPC]'";
            if (!text.Contains(oldComp))
            {
                oldComp = "  - component: {fileID: 856975809}\n  m_Layer: 0\n  m_Name: 'Host[NPC]'";
                newComp = "  - component: {fileID: 856975809}\n  - component: {fileID: 880000330}\n  m_Layer: 0\n  m_Name: 'Host[NPC]'";
            }
            if (text.Contains(oldComp))
            {
                text = text.Replace(oldComp, newComp);
                Console.WriteLine("Added MiniGameEntrance ref to Host[NPC]");
            }
            else
            {
                Console.WriteLine("WARNING: Could not find Host[NPC] component list!");
            }

            // ── 3. APPEND ALL NEW YAML BLOCKS ──────────────────────────
            sb = new StringBuilder();

            // ═════ PARENT EMPTIES (6 root objects) ═════
            WriteEmpty(880000001, 880000002, "Level", 0, 0,0,0, 0,0,0,1, 1,1,1);
            WriteEmpty(880000003, 880000004, "Anchors", 0, 0,0,0, 0,0,0,1, 1,1,1);
            WriteEmpty(880000005, 880000006, "Doors", 0, 0,0,0, 0,0,0,1, 1,1,1);
            WriteEmpty(880000007, 880000008, "WardrobeProps", 0, 0,0,0, 0,0,0,1, 1,1,1);
            WriteEmpty(880000009, 880000010, "MainHallProps", 0, 0,0,0, 0,0,0,1, 1,1,1);
            WriteEmpty(880000011, 880000012, "ArcadeProps", 0, 0,0,0, 0,0,0,1, 1,1,1);

            // ═════ WALLS (4 cubes under Level, parent=880000002) ═════
            WriteMesh(880000020, 880000021, 880000022, 880000023, 0, 10202,
                "Wall_WardrobeMainHall_TOP", 880000002, -8, 2, 9.25f, 0.5f, 4, 12.5f, false);
            WriteMesh(880000030, 880000031, 880000032, 880000033, 0, 10202,
                "Wall_WardrobeMainHall_BOT", 880000002, -8, 2, -9.25f, 0.5f, 4, 12.5f, false);
            WriteMesh(880000040, 880000041, 880000042, 880000043, 0, 10202,
                "Wall_MainHallArcade_TOP", 880000002, 8, 2, 9.25f, 0.5f, 4, 12.5f, false);
            WriteMesh(880000050, 880000051, 880000052, 880000053, 0, 10202,
                "Wall_MainHallArcade_BOT", 880000002, 8, 2, -9.25f, 0.5f, 4, 12.5f, false);

            // ═════ ROOM ANCHORS (3 under Anchors, parent=880000004) ═════
            // RoomAnchor GUID: 05a89bc3d976e954893bbae4aab89cf6
            // Y=+90 quat: (0, 0.7071068, 0, 0.7071068)  Y=-90 quat: (0, -0.7071068, 0, 0.7071068)
            WriteAnchor(880000060, 880000061, 880000062, "WardrobeSpawn", 880000004,
                -12, 0.01f, -2, 0, 0.7071068f, 0, 0.7071068f, 1);
            WriteAnchor(880000070, 880000071, 880000072, "MainHallSpawn", 880000004,
                0, 0.01f, 0, 0, 0, 0, 1, 2);
            WriteAnchor(880000080, 880000081, 880000082, "ArcadeSpawn", 880000004,
                14, 0.01f, 0, 0, -0.7071068f, 0, 0.7071068f, 3);

            // ═════ ROOM TELEPORT DOORS (4 under Doors, parent=880000006) ═════
            // RoomTeleportDoor GUID: 2d409c1010b0c1445b5a62e29cd945ec
            // Each: Empty GO + BoxCollider(trigger, size 4x4x6) + RoomTeleportDoor MB
            WriteDoor(880000090, 880000091, 880000092, 880000093, "Wardrobe_to_MainHall", -8.2f, 2);
            WriteDoor(880000100, 880000101, 880000102, 880000103, "MainHall_to_Wardrobe", -7.8f, 1);
            WriteDoor(880000110, 880000111, 880000112, 880000113, "MainHall_to_Arcade", 7.8f, 3);
            WriteDoor(880000120, 880000121, 880000122, 880000123, "Arcade_to_MainHall", 8.2f, 2);

            // ═════ WARDROBE PROPS (under WardrobeProps, parent=880000008) ═════
            WriteMesh(880000130, 880000131, 880000132, 880000133, 0, 10202,
                "Mirror", 880000008, -16, 2, 0, 0.2f, 4, 4, false);
            WriteMesh(880000140, 880000141, 880000142, 880000143, 0, 10202,
                "Shelves_NearChest_A", 880000008, -8.66f, 1.5f, 6, 4, 3, 0.4f, false);
            WriteMesh(880000150, 880000151, 880000152, 880000153, 0, 10202,
                "Shelves_NearChest_B", 880000008, -12, 1.5f, 14, 5, 3, 0.4f, false);
            WriteMesh(880000160, 880000161, 880000162, 880000163, 0, 10206,
                "Rug_UnderPlayer", 880000008, -12, 0.01f, -2, 3, 0.02f, 2, false);

            // ═════ MAIN HALL PROPS (under MainHallProps, parent=880000010) ═════
            WriteMesh(880000170, 880000171, 880000172, 880000173, 0, 10206,
                "EntranceRug", 880000010, 0, 0.01f, 0, 4, 0.02f, 3, false);
            WriteMesh(880000180, 880000181, 880000182, 880000183, 0, 10206,
                "Plant_A", 880000010, -2, 1, 14, 0.5f, 2, 0.5f, false);
            WriteMesh(880000190, 880000191, 880000192, 880000193, 0, 10207,
                "Plant_A_Leaves", 880000181, 0, 1.2f, 0, 1.6f, 1.6f, 1.6f, false);
            WriteMesh(880000200, 880000201, 880000202, 880000203, 0, 10206,
                "Plant_B", 880000010, 6, 1, 14, 0.5f, 2, 0.5f, false);
            WriteMesh(880000210, 880000211, 880000212, 880000213, 0, 10207,
                "Plant_B_Leaves", 880000201, 0, 1.2f, 0, 1.6f, 1.6f, 1.6f, false);
            WriteMesh(880000220, 880000221, 880000222, 880000223, 0, 10202,
                "NPC_BenchNearHost", 880000010, 11.15f, 0.5f, 4, 2.5f, 1, 1, false);
            WriteMesh(880000230, 880000231, 880000232, 880000233, 0, 10202,
                "WelcomeSign_InfoBoard", 880000010, 0, 3, -4, 3, 1, 0.2f, false);

            // ═════ ARCADE PROPS (under ArcadeProps, parent=880000012) ═════
            WriteMesh(880000240, 880000241, 880000242, 880000243, 0, 10202,
                "ChessTable_Top", 880000012, 14, 0.5f, -8, 2.5f, 1, 2.5f, false);
            WriteMesh(880000250, 880000251, 880000252, 880000253, 0, 10202,
                "ChessTable_Board", 880000241, 0, 0.55f, 0, 1.6f, 0.1f, 1.6f, false);
            WriteMesh(880000260, 880000261, 880000262, 880000263, 0, 10202,
                "Chair_A", 880000241, 2.5f, 0.4f, 0, 1, 0.8f, 1, false);
            WriteMesh(880000270, 880000271, 880000272, 880000273, 0, 10202,
                "Chair_B", 880000241, -2.5f, 0.4f, 0, 1, 0.8f, 1, false);
            WriteMesh(880000280, 880000281, 880000282, 880000283, 0, 10202,
                "ArcadeCabinet_A", 880000012, 19, 2.5f, -10, 0.8f, 5, 3, false);
            WriteMesh(880000290, 880000291, 880000292, 880000293, 0, 10202,
                "ArcadeCabinet_B", 880000012, 19, 2.5f, 0, 0.8f, 5, 3, false);
            WriteMesh(880000300, 880000301, 880000302, 880000303, 0, 10202,
                "ArcadeCabinet_C", 880000012, 19, 2.5f, 4, 0.8f, 5, 3, false);
            WriteMesh(880000310, 880000311, 880000312, 880000313, 0, 10202,
                "Speaker_A", 880000012, 8.5f, 2.5f, 15, 1, 1, 1, false);
            WriteMesh(880000320, 880000321, 880000322, 880000323, 0, 10202,
                "Speaker_B", 880000012, 19.5f, 2.5f, -15, 1, 1, 1, false);

            // ═════ MINIGAMEENTRANCE MB for Host[NPC] ═════
            // MiniGameEntrance GUID: e6165d96e3e0bb04a9eff0e724c20419
            WriteMB(880000330, 856975806, "e6165d96e3e0bb04a9eff0e724c20419",
                "  miniGameSceneName: Main_Ducki_Scene\n" +
                "  useMirrorIfAvailable: 1\n" +
                "  mode: 1\n" +
                "  interactKey: 101\n" +
                "  interactRadius: 3\n" +
                "  interactCooldown: 0.6\n" +
                "  displayName: CookedUp (Host NPC)\n");

            text += "\n" + sb.ToString();
            File.WriteAllText(scenePath, text);
            Console.WriteLine("Done. Appended " + sb.Length + " chars.");
        }

        // ── YAML writers ──────────────────────────────────────────────

        static void WriteEmpty(long goId, long trId, string name, long parentTrId,
            float px, float py, float pz, float rx, float ry, float rz, float rw,
            float sx, float sy, float sz, params (long, string)[] extraComps)
        {
            sb.AppendLine("--- !u!1 &" + goId);
            sb.AppendLine("GameObject:");
            sb.AppendLine("  m_ObjectHideFlags: 0");
            sb.AppendLine("  m_CorrespondingSourceObject: {fileID: 0}");
            sb.AppendLine("  m_PrefabInstance: {fileID: 0}");
            sb.AppendLine("  m_PrefabAsset: {fileID: 0}");
            sb.AppendLine("  serializedVersion: 6");
            sb.AppendLine("  m_Component:");
            sb.AppendLine("  - component: {fileID: " + trId + "}");
            foreach (var c in extraComps)
                sb.AppendLine("  - component: {fileID: " + c.Item1 + "}");
            sb.AppendLine("  m_Layer: 0");
            sb.AppendLine("  m_Name: " + name);
            sb.AppendLine("  m_TagString: Untagged");
            sb.AppendLine("  m_Icon: {fileID: 0}");
            sb.AppendLine("  m_NavMeshLayer: 0");
            sb.AppendLine("  m_StaticEditorFlags: 0");
            sb.AppendLine("  m_IsActive: 1");

            WriteTransform(trId, goId, parentTrId, px, py, pz, rx, ry, rz, rw, sx, sy, sz);

            foreach (var c in extraComps)
                sb.Append(c.Item2);
        }

        static void WriteTransform(long trId, long goId, long parentTrId,
            float px, float py, float pz, float rx, float ry, float rz, float rw,
            float sx, float sy, float sz)
        {
            sb.AppendLine("--- !u!4 &" + trId);
            sb.AppendLine("Transform:");
            sb.AppendLine("  m_ObjectHideFlags: 0");
            sb.AppendLine("  m_CorrespondingSourceObject: {fileID: 0}");
            sb.AppendLine("  m_PrefabInstance: {fileID: 0}");
            sb.AppendLine("  m_PrefabAsset: {fileID: 0}");
            sb.AppendLine("  m_GameObject: {fileID: " + goId + "}");
            sb.AppendLine("  serializedVersion: 2");
            sb.AppendLine("  m_LocalRotation: {x: " + F(rx) + ", y: " + F(ry) + ", z: " + F(rz) + ", w: " + F(rw) + "}");
            sb.AppendLine("  m_LocalPosition: {x: " + F(px) + ", y: " + F(py) + ", z: " + F(pz) + "}");
            sb.AppendLine("  m_LocalScale: {x: " + F(sx) + ", y: " + F(sy) + ", z: " + F(sz) + "}");
            sb.AppendLine("  m_ConstrainProportionsScale: 0");
            sb.AppendLine("  m_Children: []");
            sb.AppendLine("  m_Father: {fileID: " + parentTrId + "}");
            sb.AppendLine("  m_LocalEulerAnglesHint: {x: 0, y: 0, z: 0}");
        }

        static void WriteMesh(long goId, long trId, long mfId, long mrId, long bcId, int meshFid,
            string name, long parentTrId,
            float px, float py, float pz, float sx, float sy, float sz, bool hasCollider)
        {
            // GameObject
            sb.AppendLine("--- !u!1 &" + goId);
            sb.AppendLine("GameObject:");
            sb.AppendLine("  m_ObjectHideFlags: 0");
            sb.AppendLine("  m_CorrespondingSourceObject: {fileID: 0}");
            sb.AppendLine("  m_PrefabInstance: {fileID: 0}");
            sb.AppendLine("  m_PrefabAsset: {fileID: 0}");
            sb.AppendLine("  serializedVersion: 6");
            sb.AppendLine("  m_Component:");
            sb.AppendLine("  - component: {fileID: " + trId + "}");
            sb.AppendLine("  - component: {fileID: " + mfId + "}");
            sb.AppendLine("  - component: {fileID: " + mrId + "}");
            if (hasCollider && bcId != 0)
                sb.AppendLine("  - component: {fileID: " + bcId + "}");
            sb.AppendLine("  m_Layer: 0");
            sb.AppendLine("  m_Name: " + name);
            sb.AppendLine("  m_TagString: Untagged");
            sb.AppendLine("  m_Icon: {fileID: 0}");
            sb.AppendLine("  m_NavMeshLayer: 0");
            sb.AppendLine("  m_StaticEditorFlags: 0");
            sb.AppendLine("  m_IsActive: 1");

            WriteTransform(trId, goId, parentTrId, px, py, pz, 0, 0, 0, 1, sx, sy, sz);

            // MeshFilter
            sb.AppendLine("--- !u!33 &" + mfId);
            sb.AppendLine("MeshFilter:");
            sb.AppendLine("  m_ObjectHideFlags: 0");
            sb.AppendLine("  m_CorrespondingSourceObject: {fileID: 0}");
            sb.AppendLine("  m_PrefabInstance: {fileID: 0}");
            sb.AppendLine("  m_PrefabAsset: {fileID: 0}");
            sb.AppendLine("  m_GameObject: {fileID: " + goId + "}");
            sb.AppendLine("  m_Mesh: {fileID: " + meshFid + ", guid: 0000000000000000e000000000000000, type: 0}");

            // MeshRenderer
            sb.AppendLine("--- !u!23 &" + mrId);
            sb.AppendLine("MeshRenderer:");
            sb.AppendLine("  m_ObjectHideFlags: 0");
            sb.AppendLine("  m_CorrespondingSourceObject: {fileID: 0}");
            sb.AppendLine("  m_PrefabInstance: {fileID: 0}");
            sb.AppendLine("  m_PrefabAsset: {fileID: 0}");
            sb.AppendLine("  m_GameObject: {fileID: " + goId + "}");
            sb.AppendLine("  m_Enabled: 1");
            sb.AppendLine("  m_CastShadows: 1");
            sb.AppendLine("  m_ReceiveShadows: 1");
            sb.AppendLine("  m_DynamicOccludee: 1");
            sb.AppendLine("  m_StaticShadowCaster: 0");
            sb.AppendLine("  m_MotionVectors: 1");
            sb.AppendLine("  m_LightProbeUsage: 1");
            sb.AppendLine("  m_ReflectionProbeUsage: 1");
            sb.AppendLine("  m_RayTracingMode: 2");
            sb.AppendLine("  m_RayTraceProcedural: 0");
            sb.AppendLine("  m_RenderingLayerMask: 1");
            sb.AppendLine("  m_RendererPriority: 0");
            sb.AppendLine("  m_Materials:");
            sb.AppendLine("  - {fileID: 10302, guid: 0000000000000000f000000000000000, type: 0}");
            sb.AppendLine("  m_StaticBatchInfo:");
            sb.AppendLine("    firstSubMesh: 0");
            sb.AppendLine("    subMeshCount: 0");
            sb.AppendLine("  m_StaticBatchRoot: {fileID: 0}");
            sb.AppendLine("  m_ProbeAnchor: {fileID: 0}");
            sb.AppendLine("  m_LightProbeVolumeOverride: {fileID: 0}");
            sb.AppendLine("  m_ScaleInLightmap: 1");
            sb.AppendLine("  m_ReceiveGI: 1");
            sb.AppendLine("  m_PreserveUVs: 0");
            sb.AppendLine("  m_IgnoreNormalsForChartDetection: 0");
            sb.AppendLine("  m_ImportantGI: 0");
            sb.AppendLine("  m_StitchLightmapSeams: 1");
            sb.AppendLine("  m_SelectedEditorRenderState: 3");
            sb.AppendLine("  m_MinimumChartSize: 4");
            sb.AppendLine("  m_AutoUVMaxDistance: 0.5");
            sb.AppendLine("  m_AutoUVMaxAngle: 89");
            sb.AppendLine("  m_LightmapParameters: {fileID: 0}");
            sb.AppendLine("  m_SortingLayerID: 0");
            sb.AppendLine("  m_SortingLayer: 0");
            sb.AppendLine("  m_SortingOrder: 0");
            sb.AppendLine("  m_AdditionalVertexStreams: {fileID: 0}");
        }

        static void WriteMB(long mbId, long goId, string scriptGuid, string fields)
        {
            sb.AppendLine("--- !u!114 &" + mbId);
            sb.AppendLine("MonoBehaviour:");
            sb.AppendLine("  m_ObjectHideFlags: 0");
            sb.AppendLine("  m_CorrespondingSourceObject: {fileID: 0}");
            sb.AppendLine("  m_PrefabInstance: {fileID: 0}");
            sb.AppendLine("  m_PrefabAsset: {fileID: 0}");
            sb.AppendLine("  m_GameObject: {fileID: " + goId + "}");
            sb.AppendLine("  m_Enabled: 1");
            sb.AppendLine("  m_EditorHideFlags: 0");
            sb.AppendLine("  m_Script: {fileID: 11500000, guid: " + scriptGuid + ", type: 3}");
            sb.AppendLine("  m_Name: ");
            sb.AppendLine("  m_EditorClassIdentifier: ");
            sb.Append(fields);
        }

        static void WriteAnchor(long goId, long trId, long mbId, string name, long parentTrId,
            float px, float py, float pz, float rx, float ry, float rz, float rw, int roomId)
        {
            var mbFields = "  room: " + roomId + "\n  customId: \n";
            var mbYaml = BuildMB(mbId, goId, "05a89bc3d976e954893bbae4aab89cf6", mbFields);
            WriteEmpty(goId, trId, name, parentTrId, px, py, pz, rx, ry, rz, rw, 1, 1, 1, (mbId, mbYaml));
        }

        static void WriteDoor(long goId, long trId, long bcId, long mbId, string name, float xPos, int destRoom)
        {
            // BoxCollider (trigger)
            var bcYaml = new StringBuilder();
            bcYaml.AppendLine("--- !u!65 &" + bcId);
            bcYaml.AppendLine("BoxCollider:");
            bcYaml.AppendLine("  m_ObjectHideFlags: 0");
            bcYaml.AppendLine("  m_CorrespondingSourceObject: {fileID: 0}");
            bcYaml.AppendLine("  m_PrefabInstance: {fileID: 0}");
            bcYaml.AppendLine("  m_PrefabAsset: {fileID: 0}");
            bcYaml.AppendLine("  m_GameObject: {fileID: " + goId + "}");
            bcYaml.AppendLine("  m_Material: {fileID: 0}");
            bcYaml.AppendLine("  m_IncludeLayers:");
            bcYaml.AppendLine("    serializedVersion: 2");
            bcYaml.AppendLine("    m_Bits: 0");
            bcYaml.AppendLine("  m_ExcludeLayers:");
            bcYaml.AppendLine("    serializedVersion: 2");
            bcYaml.AppendLine("    m_Bits: 0");
            bcYaml.AppendLine("  m_LayerOverridePriority: 0");
            bcYaml.AppendLine("  m_IsTrigger: 1");
            bcYaml.AppendLine("  m_ProvidesContacts: 0");
            bcYaml.AppendLine("  m_Enabled: 1");
            bcYaml.AppendLine("  serializedVersion: 3");
            bcYaml.AppendLine("  m_Size: {x: 4, y: 4, z: 6}");
            bcYaml.AppendLine("  m_Center: {x: 0, y: 0, z: 0}");

            // RoomTeleportDoor MB
            var mbFields =
                "  destinationRoom: " + destRoom + "\n" +
                "  destinationCustomId: \n" +
                "  destinationOverride: {fileID: 0}\n" +
                "  requireInteractKey: 1\n" +
                "  interactKey: 101\n" +
                "  interactRadius: 3.5\n" +
                "  cameraToTeleport: {fileID: 0}\n" +
                "  autoAdjustCameraFollow: 1\n" +
                "  teleportVfxPrefab: {fileID: 0}\n" +
                "  fadeSeconds: 0.25\n";
            var mbYaml = BuildMB(mbId, goId, "2d409c1010b0c1445b5a62e29cd945ec", mbFields);

            WriteEmpty(goId, trId, name, 880000006,
                xPos, 1.5f, 0, 0, 0, 0, 1, 1, 1, 1,
                (bcId, bcYaml.ToString()), (mbId, mbYaml));
        }

        static string BuildMB(long mbId, long goId, string scriptGuid, string fields)
        {
            var s = new StringBuilder();
            s.AppendLine("--- !u!114 &" + mbId);
            s.AppendLine("MonoBehaviour:");
            s.AppendLine("  m_ObjectHideFlags: 0");
            s.AppendLine("  m_CorrespondingSourceObject: {fileID: 0}");
            s.AppendLine("  m_PrefabInstance: {fileID: 0}");
            s.AppendLine("  m_PrefabAsset: {fileID: 0}");
            s.AppendLine("  m_GameObject: {fileID: " + goId + "}");
            s.AppendLine("  m_Enabled: 1");
            s.AppendLine("  m_EditorHideFlags: 0");
            s.AppendLine("  m_Script: {fileID: 11500000, guid: " + scriptGuid + ", type: 3}");
            s.AppendLine("  m_Name: ");
            s.AppendLine("  m_EditorClassIdentifier: ");
            s.Append(fields);
            return s.ToString();
        }

        static string F(float v)
        {
            return v.ToString("0.########", System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
