using MelonLoader;
using HarmonyLib;
using RumbleModdingAPI.RMAPI;
using UnityEngine;
using UnityEngine.Rendering;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using System.Linq;
using Il2CppRUMBLE.Environment;
using UnityEngine.Playables;
using Il2CppRUMBLE.Managers;
using Il2CppRUMBLE.Players.Subsystems;
using Il2CppRUMBLE.Players;
using System.Collections;
using Il2CppRUMBLE.Utilities;
using System.Collections.Generic;
using Il2CppPhoton.Realtime;
using Il2CppExitGames.Client.Photon;
//using System.Collections.Generic;
//using Il2CppSystem;

namespace RealScenery {
    public class Main : Utilities.RumbleMod {
        public static bool alreadyEnabled = false;
        public override void OnLateInitializeMelon() {
            Actions.onMapInitialized += (string map) => {
                alreadyEnabled = false;
                if (map == "Gym") {
                    RegisterEvents();
                    AddCollider(GameObjects.Gym.SCENE.GYMVista.GetGameObject());
                    ChangeCameraClipPlane();
                    RemoveGymKillBox();
                } else if (map == "Park") {
                    PlayerManager manager = Singleton<PlayerManager>.instance;
                    if (Calls.Players.IsHost()) {
                        MelonCoroutines.Start(DoPark());
                        SendEnable();
                        alreadyEnabled = true;
                        return;
                    }
                }
            };
        }
        public override void OnEvent(List<Il2CppSystem.Object> data) {
            if (alreadyEnabled) return;
            MelonCoroutines.Start(DoPark());
            alreadyEnabled = true;
        }

        private void SendEnable() {
            var data = new List<Il2CppSystem.Object>();
            string enabled = "true";
            data.Add(((Il2CppSystem.String)enabled));
            RaiseEventOptions options = new RaiseEventOptions() {
                Receivers = ReceiverGroup.Others,
                CachingOption = EventCaching.AddToRoomCache
            };
            RaiseEvent(data, options, SendOptions.SendReliable);
        }

        private IEnumerator DoPark() {
            yield return(new WaitForSeconds(3)); // It might be the case that the event arrives before the park is finished loading, and if so I really don't want to have to test this twice
            AddCollider(GameObjects.Park.SCENE.ParkVIsta.GetGameObject());
            RemoveParkKillBox();
            ChangeCameraClipPlane();
            yield break;
        }
        private void RemoveGymKillBox() {
            GameObject playerKillBox = GameObjects.Gym.LOGIC.Bounds.SceneBoundaryPlayerGYM.GetGameObject();
            GameObject structureKillBox = GameObjects.Gym.LOGIC.Bounds.SceneBoundaryStructuresGYM.GetGameObject();
            playerKillBox.transform.localScale = new Vector3(10000, 10000, 10000);
            structureKillBox.transform.localScale = new Vector3(10000, 10000, 10000);
        }

        private void RemoveParkKillBox() {
            GameObject playerKillBox = GameObjects.Park.LOGIC.Bounds.SceneBoundaryPlayerGYM.GetGameObject();
            GameObject structureKillBox = GameObjects.Park.LOGIC.Bounds.SceneBoundaryStructuresGYM.GetGameObject();
            playerKillBox.transform.localScale = new Vector3(10000, 10000, 10000);
            structureKillBox.transform.localScale = new Vector3(10000, 10000, 10000);
        }

        private void ChangeCameraClipPlane() {
            foreach (Camera cam in Camera.allCameras) {
                cam.farClipPlane = 10000;
            }
            //rock cam
            PlayerLIV liv = PlayerManager.instance.localPlayer.Controller.GetComponentInChildren<PlayerLIV>();
            liv.LckTablet.selfieCamera._camera.farClipPlane = 10000;
            liv.LckTablet.thirdPersonCamera._camera.farClipPlane = 10000;
            liv.LckTablet.firstPersonCamera._camera.farClipPlane = 10000;

        }
        private void AddCollider(GameObject scenery) {            
            scenery.layer = 9;
            MeshFilter filter = scenery.GetComponent<MeshFilter>();
            Mesh mesh = filter.mesh;
            Mesh readableMesh = MakeReadableMeshCopy(mesh);

            MeshCollider collider = scenery.AddComponent<MeshCollider>();
            collider.sharedMesh = readableMesh;
        }

        public static Mesh MakeReadableMeshCopy(Mesh nonReadableMesh) {
            Mesh meshCopy = new Mesh();
            meshCopy.indexFormat = nonReadableMesh.indexFormat;

            // Handle vertices
            GraphicsBuffer verticesBuffer = nonReadableMesh.GetVertexBuffer(0);
            int totalSize = verticesBuffer.stride * verticesBuffer.count;
            Il2CppStructArray<byte> data = new Il2CppStructArray<byte>(totalSize);

            verticesBuffer.GetData(data.Cast<Il2CppSystem.Array>());
            meshCopy.SetVertexBufferParams(nonReadableMesh.vertexCount, nonReadableMesh.GetVertexAttributes());
            meshCopy.SetVertexBufferData(data, 0, 0, totalSize);
            verticesBuffer.Release();

            //// Handle triangles
            meshCopy.subMeshCount = nonReadableMesh.subMeshCount;
            GraphicsBuffer indexesBuffer = nonReadableMesh.GetIndexBuffer();
            int tot = indexesBuffer.stride * indexesBuffer.count;
            Il2CppStructArray<byte> indexesData = new Il2CppStructArray<byte>(tot);
            indexesBuffer.GetData(indexesData.Cast<Il2CppSystem.Array>());
            meshCopy.SetIndexBufferParams(indexesBuffer.count, nonReadableMesh.indexFormat);
            meshCopy.SetIndexBufferData(indexesData, 0, 0, tot);
            indexesBuffer.Release();

            // Restore submesh structure
            uint currentIndexOffset = 0;
            for (int i = 0; i < meshCopy.subMeshCount; i++) {
                uint subMeshIndexCount = nonReadableMesh.GetIndexCount(i);
                meshCopy.SetSubMesh(i, new SubMeshDescriptor((int)currentIndexOffset, (int)subMeshIndexCount));
                currentIndexOffset += subMeshIndexCount;
            }

            // Recalculate normals and bounds
            meshCopy.RecalculateNormals();
            meshCopy.RecalculateBounds();

            return meshCopy;
        }
    }
}

