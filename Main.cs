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
using MelonLoader.Modules;
using Il2CppRUMBLE.Networking.MatchFlow;
using System.Security.Policy;
using System.Runtime.Remoting.Metadata.W3cXsd2001;
//using System.Collections.Generic;
//using Il2CppSystem;

namespace RealScenery {
    public class Main : Utilities.RumbleMod {
        public static bool alreadyEnabled = false;
        private static bool alreadyLoadedScenery = false;
        private static bool loadingSceneryIntoDDOL = false;
        private static GameObject gymCollision, gym, gymMoss, ring, ringCollision, ringLeaves, pit, pitCollision, park, parkCollision, loadingBox;
        private static string lastMap = "";
        public override void OnLateInitializeMelon() {
            Actions.onMapInitialized += (string map) => {
                if (map == lastMap) {
                    return;
                }
                lastMap = map;
                alreadyEnabled = false;
                if(!loadingSceneryIntoDDOL && alreadyLoadedScenery) {
                    DissableAllScenery();
                }
                if (map == "Gym") {
                    RegisterEvents();
                    if (loadingSceneryIntoDDOL) {
                        loadingSceneryIntoDDOL = false;
                        GameObjects.Gym.INTERACTABLES.Notifications.NotificationSlabOther.GetGameObject().SetActive(false); // it displays a message saying matchmaking failed
                    }
                    if (!alreadyLoadedScenery) {
                        alreadyLoadedScenery = true;
                        loadingSceneryIntoDDOL = true;
                        MelonCoroutines.Start(GetSceneryFromAllScenes());
                    } else {
                        AddCollider(GameObjects.Gym.SCENE.GYMVista.GetGameObject());
                        ChangeCameraClipPlane();
                        RemoveGymKillBox();
                        PlaceRingInGym();
                        PlacePitInGym();
                        PlaceParkInGym();
                    }
                } else if (map == "Park" && !loadingSceneryIntoDDOL) {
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
            PlaceGymInPark();
            PlacePitInPark();
            PlaceRingInPark();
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

        private GameObject LoadingSide() {
            GameObject side = GameObject.CreatePrimitive(PrimitiveType.Cube);
            side.GetComponent<Renderer>().material.shader = Shader.Find("Universal Render Pipeline/Unlit");
            side.GetComponent<Renderer>().material.color = new Color(0, 0, 0);
            return (side);
        }
        private void CreateLoadingBox() {
            loadingBox = new GameObject();
            GameObject top = LoadingSide();
            top.transform.parent = loadingBox.transform;
            top.transform.position = new Vector3(0, 1f, 0);
            GameObject bottom = LoadingSide();
            bottom.transform.parent = loadingBox.transform;
            bottom.transform.position = new Vector3(0, -1f, 0);
            GameObject front = LoadingSide();
            front.transform.parent = loadingBox.transform;
            front.transform.position = new Vector3(0, 0, 1f);
            GameObject back = LoadingSide();
            back.transform.parent = loadingBox.transform;
            back.transform.position = new Vector3(0, 0, -1f);
            GameObject left = LoadingSide();
            left.transform.parent = loadingBox.transform;
            left.transform.position = new Vector3(1f, 0, 0);
            GameObject right = LoadingSide();
            right.transform.parent = loadingBox.transform;
            right.transform.position = new Vector3(-1f, 0, 0);
            loadingBox.transform.localScale = new Vector3(1, 2, 1);
            GameObject.DontDestroyOnLoad(loadingBox);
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

        private IEnumerator GetSceneryFromAllScenes() {
            CreateLoadingBox();
            loadingBox.transform.position = new Vector3(0, 2, 0);
            AsyncOperation ringLoad = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Map0");
            while (!ringLoad.isDone) {
                yield return null;
            }
            ring = GameObject.Instantiate(GameObjects.Map0.Scene.Map0.GetGameObject());
            ring.SetActive(false);
            GameObject.DontDestroyOnLoad(ring);
            ringCollision = GameObject.Instantiate(GameObjects.Map0.Scene.Map0Collission.GetGameObject());
            ringCollision.SetActive(false);
            ringCollision.transform.GetChild(2).gameObject.layer = 9;
            GameObject.DontDestroyOnLoad(ringCollision);
            ringLeaves = GameObject.Instantiate(GameObjects.Map0.Scene.Map0Leaves.GetGameObject());
            ringLeaves.SetActive(false);
            GameObject.DontDestroyOnLoad(ringLeaves);

            AsyncOperation pitLoad = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Map1");
            while (!pitLoad.isDone) {
                yield return null;
            }
            pit = GameObject.Instantiate(GameObjects.Map1.Scene.MAP1.GetGameObject());
            pit.SetActive(false);
            GameObject.DontDestroyOnLoad(pit);
            pitCollision = GameObject.Instantiate(GameObjects.Map1.Scene.MAP1Collission.GetGameObject());
            pitCollision.SetActive(false);
            pitCollision.transform.GetChild(1).gameObject.layer = 9;
            GameObject.DontDestroyOnLoad(pitCollision);

            AsyncOperation parkLoad = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Park");
            while (!parkLoad.isDone) {
                yield return null;
            }
            park = GameObject.Instantiate(GameObjects.Park.SCENE.PARK.GetGameObject());
            park.SetActive(false);
            GameObject.DontDestroyOnLoad(park);
            parkCollision = GameObject.Instantiate(GameObjects.Park.SCENE.PARKCollission.GetGameObject());
            parkCollision.SetActive(false);
            GameObject.DontDestroyOnLoad(parkCollision);

            UnityEngine.SceneManagement.SceneManager.LoadScene("Gym");
            yield return new WaitForSeconds(1);
            gymCollision = GameObject.Instantiate(GameObjects.Gym.SCENE.GYMCollission.GetGameObject());
            gymCollision.SetActive(false);
            GameObject.DontDestroyOnLoad(gymCollision);
            gym = GameObject.Instantiate(GameObjects.Gym.SCENE.GYM.GetGameObject());
            gym.SetActive(false);
            GameObject.DontDestroyOnLoad(gym);
            gymMoss = GameObject.Instantiate(GameObjects.Gym.SCENE.GYMMoss.GetGameObject());
            gymMoss.SetActive(false);
            GameObject.DontDestroyOnLoad(gymMoss);
            GameObject.Destroy(loadingBox);
            yield break;
        }

        private void PlaceRingInGym() {
            Vector3 ringOffset = new Vector3(-331.4998f, -187.7678f, -652.6992f);
            ring.SetActive(true);
            ring.transform.position = ringOffset;
            ringCollision.SetActive(true);
            ringCollision.transform.position = ringOffset;
            ringLeaves.SetActive(true);
            ringLeaves.transform.position = ringOffset;
        }

        private void PlacePitInGym() {
            Vector3 pitOffset = new Vector3(465.6506f, 146.4798f, -707.935f);
            Quaternion pitRotation = Quaternion.Euler(-0, 99.9184f, 0);
            pit.SetActive(true);
            pit.transform.position = pitOffset;
            pit.transform.rotation = pitRotation;
            pitCollision.SetActive(true); 
            pitCollision.transform.position = pitOffset;
            pitCollision.transform.rotation = pitRotation;
            GameObject pitEntranceCollision = GameObject.CreatePrimitive(PrimitiveType.Cube);
            GameObject.Destroy(pitEntranceCollision.GetComponent<Renderer>());
            //pitEntranceCollision.GetComponent<Renderer>().material.shader = Shader.Find("Universal Render Pipeline/Lit");
            pitEntranceCollision.layer = 9;
            pitEntranceCollision.transform.position = new Vector3(451.4003f, 164.6153f, -663.3172f);
            pitEntranceCollision.transform.localScale = new Vector3(30.2875f, 0.5f, 34.442f);
            pitEntranceCollision.transform.rotation = Quaternion.Euler(353.3074f, 0, 0);
        }

        private void PlaceParkInGym() {
            Vector3 parkOffset = new Vector3(617.8049f, -605.7864f, -239.9187f);
            Quaternion parkRotation = Quaternion.Euler(-0f, 210.0365f, 0f);
            park.SetActive(true);
            park.transform.position = parkOffset;
            park.transform.rotation = parkRotation;
            parkCollision.SetActive(true);
            parkCollision.transform.position = parkOffset;
            parkCollision.transform.rotation = parkRotation;
        }

        private void PlaceRingInPark() {
            Vector3 offset = new Vector3(598.605f, 435.6898f, 835.7606f);
            Quaternion rot = Quaternion.Euler(-0f, 143.6651f, 0f);
            ring.SetActive(true);
            ring.transform.position = offset;
            ring.transform.rotation = rot;
            ringCollision.SetActive(true);
            ringCollision.transform.position = offset;
            ringCollision.transform.rotation = rot;
        }

        private void PlacePitInPark() {
            Vector3 pitOffset = new Vector3(-110.7695f, 763.5485f, 480.8831f);
            Quaternion pitRotation = Quaternion.Euler(-0f, 270.3223f, 0f);
            pit.SetActive(true);
            pit.transform.position = pitOffset;
            pit.transform.rotation = pitRotation;
            pitCollision.SetActive(true);
            pitCollision.transform.position = pitOffset;
            pitCollision.transform.rotation = pitRotation;
            GameObject pitEntranceCollision = GameObject.CreatePrimitive(PrimitiveType.Cube);
            GameObject.Destroy(pitEntranceCollision.GetComponent<Renderer>());
            //pitEntranceCollision.GetComponent<Renderer>().material.shader = Shader.Find("Universal Render Pipeline/Lit");
            pitEntranceCollision.layer = 9;
            pitEntranceCollision.transform.position = new Vector3(-87.9573f, 781.2126f, 445.5321f);
            pitEntranceCollision.transform.localScale = new Vector3(30.2875f, 0.5f, 34.442f);
            pitEntranceCollision.transform.rotation = Quaternion.Euler(353.3074f, 156.0481f, 0);
        }

        private void PlaceGymInPark() {
            Vector3 offset = new Vector3(636.7192f, 636.8054f, 102.7793f);
            Quaternion rot = Quaternion.Euler(-0, 155.581f, 0);
            gym.SetActive(true);
            gym.transform.position = offset;
            gym.transform.rotation = rot;
            gymCollision.SetActive(true);
            gymCollision.transform.position = offset;
            gymCollision.transform.rotation = rot;
            gymMoss.SetActive(true);
            gymMoss.transform.position = offset;
            gymMoss.transform.rotation = Quaternion.Euler(270, 155.581f, 0);
        }

        private void DissableAllScenery() {
            ring.SetActive(false);
            ringCollision.SetActive(false);
            ringLeaves.SetActive(false);
            
            pit.SetActive(false);
            pitCollision.SetActive(false);

            park.SetActive(false);
            parkCollision.SetActive(false);

            gym.SetActive(false);
            gymCollision.SetActive(false);
            gymMoss.SetActive(false);
        }
    }
}

