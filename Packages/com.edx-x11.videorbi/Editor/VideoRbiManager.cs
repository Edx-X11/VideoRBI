using System.Linq;
using System.Reflection;
using UdonSharp;
using UnityEditor;
using UnityEngine;
using VRC.Udon;

namespace RBI
{
    [InitializeOnLoad]
    public class VideoRbiManager
    {
        [MenuItem("Tools/VideoRBI/Add \"Sync Video Player\" Prefab to Scene", false, 1100)]
        [MenuItem("GameObject/VideoRBI/Sync Video Player", false, 100)]
        public static void AddSyncPlayerToScene()
        {
            GameObject added = MenuUtil.AddPrefabToActiveOrScene("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Sync Video Player.prefab");
            if (added) VideoRbiSetupWindow.NameInScene(added, "RBI-Videoplayer");
            Selection.activeObject = added;
        }

        [MenuItem("GameObject/VideoRBI/Other Video Players/Sync Video Player Template", false, 201)]
        public static void AddSyncPlayerTemplateToScene()
        {
            Selection.activeObject = MenuUtil.AddPrefabToActiveOrScene("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Other Video Players/Base/Sync Video Player Base.prefab");
        }

        [MenuItem("GameObject/VideoRBI/Other Video Players/Local Video Player Template", false, 202)]
        public static void AddLocalPlayerTemplateToScene()
        {
            Selection.activeObject = MenuUtil.AddPrefabToActiveOrScene("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Other Video Players/Base/Local Video Player Base.prefab");
        }

        [MenuItem("GameObject/VideoRBI/Other Video Players/Basic Sync Video Player", false, 301)]
        public static void AddBasicSyncPlayerToScene()
        {
            GameObject added = MenuUtil.AddPrefabToActiveOrScene("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Other Video Players/Basic Sync Video Player.prefab");
            if (added) VideoRbiSetupWindow.NameInScene(added, "RBI-Videoplayer (Basic)");
            Selection.activeObject = added;
        }

        [MenuItem("GameObject/VideoRBI/Other Video Players/Local Video Player AVPro", false, 302)]
        public static void AddLocalAVProPlayerToScene()
        {
            GameObject added = MenuUtil.AddPrefabToActiveOrScene("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Other Video Players/Local Video Player AVPro.prefab");
            if (added) VideoRbiSetupWindow.NameInScene(added, "RBI-Videoplayer (Local AVPro)");
            Selection.activeObject = added;
        }

        [MenuItem("GameObject/VideoRBI/Other Video Players/Local Video Player Unity", false, 303)]
        public static void AddLocalUnityPlayerToScene()
        {
            GameObject added = MenuUtil.AddPrefabToActiveOrScene("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Other Video Players/Local Video Player Unity.prefab");
            if (added) VideoRbiSetupWindow.NameInScene(added, "RBI-Videoplayer (Local Unity)");
            Selection.activeObject = added;
        }

        [MenuItem("GameObject/VideoRBI/Other Video Players/Sync Video Player Full", false, 304)]
        public static void AddSyncPlayerFullToScene()
        {
            GameObject added = MenuUtil.AddPrefabToActiveOrScene("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Other Video Players/Sync Video Player Full.prefab");
            if (added) VideoRbiSetupWindow.NameInScene(added, "RBI-Videoplayer (Full)");
            Selection.activeObject = added;
        }

        [MenuItem("GameObject/VideoRBI/UI/Sync Video Player Controls", false, 211)]
        public static void AddSyncPlayerControlsToScene()
        {
            Undo.SetCurrentGroupName("Add Controls");
            int undoGroup = Undo.GetCurrentGroup();

            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>("Packages/com.edx-x11.videorbi/Runtime/Prefabs/UI/PlayerControls.prefab");
            if (asset != null)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(asset);

                if (Selection.activeTransform) {
                    SyncPlayer vp = Selection.activeTransform.GetComponent<SyncPlayer>();
                    if (!vp)
                        vp = Selection.activeTransform.GetComponentInParent<SyncPlayer>();

                    if (vp)
                    {
                        PlayerControls com = instance.GetComponent<PlayerControls>();
                        if (com)
                        {
                            Undo.RecordObject(com, "Set References");
                            com.videoPlayer = vp;

                            //AudioManager audioMan = vp.GetComponentInChildren<AudioManager>();
                            //if (audioMan && audioMan.videoPlayer == vp)
                            //    com.audioManager = audioMan;

                            EditorUtility.SetDirty(com);
                        }

                        Undo.SetTransformParent(instance.transform, vp.transform, "Set Parent");
                        EditorUtility.SetDirty(instance.transform);
                        EditorUtility.SetDirty(vp.transform);
                    }
                }

                EditorGUIUtility.PingObject(instance);
            }

            Undo.CollapseUndoOperations(undoGroup);
        }

        [MenuItem("GameObject/VideoRBI/UI/Local Video Player Controls", false, 212)]
        public static void AddLocalPlayerControlsToScene()
        {
            Undo.SetCurrentGroupName("Add Local Controls");
            int undoGroup = Undo.GetCurrentGroup();

            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>("Packages/com.edx-x11.videorbi/Runtime/Prefabs/UI/LocalControlsSlim.prefab");
            if (asset != null)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(asset);

                if (Selection.activeTransform)
                {
                    RBIVideoPlayer vp = Selection.activeTransform.GetComponent<RBIVideoPlayer>();
                    if (!vp)
                        vp = Selection.activeTransform.GetComponentInParent<RBIVideoPlayer>();

                    if (vp)
                    {
                        LocalControlsSlim com = instance.GetComponent<LocalControlsSlim>();
                        if (com)
                        {
                            Undo.RecordObject(com, "Set References");
                            com.videoPlayer = vp;

                            //AudioManager audioMan = vp.GetComponentInChildren<AudioManager>();
                            //if (audioMan && audioMan.videoPlayer == vp)
                            //    com.audioManager = audioMan;

                            EditorUtility.SetDirty(com);
                        }

                        Undo.SetTransformParent(instance.transform, vp.transform, "Set Parent");
                        EditorUtility.SetDirty(instance.transform);
                        EditorUtility.SetDirty(vp.transform);
                    }
                }

                EditorGUIUtility.PingObject(instance);
            }

            Undo.CollapseUndoOperations(undoGroup);
        }

        [MenuItem("GameObject/VideoRBI/UI/Playlist UI", false, 300)]
        public static void AddPlaylistUIToScene()
        {
            Undo.SetCurrentGroupName("Add Playlist UI");
            int undoGroup = Undo.GetCurrentGroup();

            RBIVideoPlayer vp = GetVideoPlayer();
            if (vp)
            {
                if (vp is SyncPlayer && vp.SourceManager)
                {
                    Playlist found = vp.SourceManager.sources.FirstOrDefault(s => s is Playlist) as Playlist;
                    if (!found)
                    {
                        if (!EditorUtility.DisplayDialog("Playlist Not Found", "The associated video player is not currently configured with a playlist.  The prefab will need to be manually associated with a playlist.", "Place prefab anyway", "Cancel"))
                            return;
                    }

                    GameObject playlistObj = MenuUtil.AddPrefabToObject("Packages/com.edx-x11.videorbi/Runtime/Prefabs/UI/Playlist UI.prefab", vp.transform);
                    PlaylistUI ui = playlistObj.GetComponentInChildren<PlaylistUI>();

                    if (found && ui)
                    {
                        Undo.RecordObject(ui, "Set Playlist");
                        ui.playlist = found;
                        EditorUtility.SetDirty(ui);
                    }
                }
            }
            else
                MenuUtil.AddPrefabToScene("Packages/com.edx-x11.videorbi/Runtime/Prefabs/UI/PlaylistUI.prefab");

            Undo.CollapseUndoOperations(undoGroup);
        }

        [MenuItem("GameObject/VideoRBI/UI/Load Playlist Button", false, 301)]
        public static void AddPlaylistLoadButtonToScene()
        {
            Undo.SetCurrentGroupName("Add Playlist Load Button");
            int undoGroup = Undo.GetCurrentGroup();

            RBIVideoPlayer vp = GetVideoPlayer();
            if (vp)
            {
                GameObject playlistObj = MenuUtil.AddPrefabToObject("Packages/com.edx-x11.videorbi/Runtime/Prefabs/UI/PlaylistLoadButton.prefab", vp.transform);
                if (vp is SyncPlayer && vp.SourceManager)
                {
                    Playlist found = vp.sourceManager.sources.FirstOrDefault(s => s is Playlist) as Playlist;
                    PlaylistLoadData ui = playlistObj.GetComponent<PlaylistLoadData>();

                    if (found && ui)
                    {
                        Undo.RecordObject(ui, "Set Playlist");
                        ui.playlist = found;
                        EditorUtility.SetDirty(ui);
                    }
                }
            }
            else
                MenuUtil.AddPrefabToScene("Packages/com.edx-x11.videorbi/Runtime/Prefabs/UI/PlaylistLoadButton.prefab");

            Undo.CollapseUndoOperations(undoGroup);
        }

        [MenuItem("GameObject/VideoRBI/UI/Queue UI", false, 302)]
        public static void AddQueueUIToScene()
        {
            Undo.SetCurrentGroupName("Add Queue UI");
            int undoGroup = Undo.GetCurrentGroup();

            RBIVideoPlayer vp = GetVideoPlayer();
            if (vp)
            {
                if (vp is SyncPlayer && vp.SourceManager)
                {
                    PlaylistQueue found = vp.SourceManager.sources.FirstOrDefault(s => s is PlaylistQueue) as PlaylistQueue;
                    if (!found)
                    {
                        if (!EditorUtility.DisplayDialog("Queue Not Found", "The associated video player is not currently configured with a queue.  The prefab will need to be manually associated with a queue.", "Place prefab anyway", "Cancel"))
                            return;
                    }

                    GameObject playlistObj = MenuUtil.AddPrefabToObject("Packages/com.edx-x11.videorbi/Runtime/Prefabs/UI/Queue UI.prefab", vp.transform);
                    PlaylistQueueUI queueUI = playlistObj.GetComponentInChildren<PlaylistQueueUI>();

                    if (found && queueUI)
                    {
                        Undo.RecordObject(queueUI, "Set Queue");
                        queueUI.queue = found;
                        EditorUtility.SetDirty(queueUI);
                    }
                }
            }
            else
                MenuUtil.AddPrefabToScene("Packages/com.edx-x11.videorbi/Runtime/Prefabs/UI/Queue UI.prefab");

            Undo.CollapseUndoOperations(undoGroup);
        }

        [MenuItem("GameObject/VideoRBI/Video Sources/Add Unity Video Source", true, 220)]
        public static bool AddUnityVideoSourceTest()
        {
            return GetVideoManagerRoot() != null;
        }

        [MenuItem("GameObject/VideoRBI/Video Sources/Add Unity Video Source", false, 220)]
        public static void AddUnityVideoSource()
        {
            AddVideoSource("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Video Sources/UnityTemplate.prefab", GetVideoManagerRoot());
        }

        [MenuItem("GameObject/VideoRBI/Video Sources/Add AVPro Source", true, 221)]
        public static bool AddAVProSourceTest()
        {
            return GetVideoManagerRoot() != null;
        }

        [MenuItem("GameObject/VideoRBI/Video Sources/Add AVPro Source", false, 221)]
        public static void AddAVProSource()
        {
            AddVideoSource("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Video Sources/AVProTemplate.prefab", GetVideoManagerRoot());
        }

        [MenuItem("GameObject/VideoRBI/Video Sources/Add Unity Video 1080p Source", true, 300)]
        public static bool AddUnityVideoSource1080Test()
        {
            return GetVideoManagerRoot() != null;
        }

        [MenuItem("GameObject/VideoRBI/Video Sources/Add Unity Video 1080p Source", false, 300)]
        public static void AddUnityVideoSource1080()
        {
            AddVideoSource("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Video Sources/Unity1080.prefab", GetVideoManagerRoot());
        }

        [MenuItem("GameObject/VideoRBI/Video Sources/Add Unity Video 720p Source", true, 301)]
        public static bool AddUnityVideoSource720Test()
        {
            return GetVideoManagerRoot() != null;
        }

        [MenuItem("GameObject/VideoRBI/Video Sources/Add Unity Video 720p Source", false, 301)]
        public static void AddUnityVideoSource720()
        {
            AddVideoSource("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Video Sources/Unity720.prefab", GetVideoManagerRoot());
        }

        [MenuItem("GameObject/VideoRBI/Video Sources/Add Unity Video 360p Source", true, 302)]
        public static bool AddUnityVideoSource360Test()
        {
            return GetVideoManagerRoot() != null;
        }

        [MenuItem("GameObject/VideoRBI/Video Sources/Add Unity Video 360p Source", false, 302)]
        public static void AddUnityVideoSource360()
        {
            AddVideoSource("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Video Sources/Unity360.prefab", GetVideoManagerRoot());
        }

        [MenuItem("GameObject/VideoRBI/Video Sources/Add AVPro 1080p Source", true, 400)]
        public static bool AddAVProSource1080Test()
        {
            return GetVideoManagerRoot() != null;
        }

        [MenuItem("GameObject/VideoRBI/Video Sources/Add AVPro 1080p Source", false, 400)]
        public static void AddAVProSource1080()
        {
            AddVideoSource("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Video Sources/AVPro1080.prefab", GetVideoManagerRoot());
        }

        [MenuItem("GameObject/VideoRBI/Video Sources/Add AVPro 1080p Low-Latency Source", true, 401)]
        public static bool AddAVProSource1080LLTest()
        {
            return GetVideoManagerRoot() != null;
        }

        [MenuItem("GameObject/VideoRBI/Video Sources/Add AVPro 1080p Low-Latency Source", false, 401)]
        public static void AddAVProSource1080LL()
        {
            AddVideoSource("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Video Sources/AVPro1080LL.prefab", GetVideoManagerRoot());
        }

        [MenuItem("GameObject/VideoRBI/Video Sources/Add AVPro 720p Source", true, 402)]
        public static bool AddAVProSource720Test()
        {
            return GetVideoManagerRoot() != null;
        }

        [MenuItem("GameObject/VideoRBI/Video Sources/Add AVPro 720p Source", false, 402)]
        public static void AddAVProSource720()
        {
            AddVideoSource("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Video Sources/AVPro720.prefab", GetVideoManagerRoot());
        }

        [MenuItem("GameObject/VideoRBI/Video Sources/Add AVPro 720p Low-Latency Source", true, 403)]
        public static bool AddAVProSource720LLTest()
        {
            return GetVideoManagerRoot() != null;
        }

        [MenuItem("GameObject/VideoRBI/Video Sources/Add AVPro 720p Low-Latency Source", false, 403)]
        public static void AddAVProSource720LL()
        {
            AddVideoSource("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Video Sources/AVPro720LL.prefab", GetVideoManagerRoot());
        }

        [MenuItem("GameObject/VideoRBI/Video Sources/Add AVPro 360p Source", true, 404)]
        public static bool AddAVProSource360Test()
        {
            return GetVideoManagerRoot() != null;
        }

        [MenuItem("GameObject/VideoRBI/Video Sources/Add AVPro 360p Source", false, 404)]
        public static void AddAVProSource360()
        {
            AddVideoSource("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Video Sources/AVPro360.prefab", GetVideoManagerRoot());
        }

        [MenuItem("GameObject/VideoRBI/Video Sources/Add AVPro 360p Low-Latency Source", true, 405)]
        public static bool AddAVProSource360LLTest()
        {
            return GetVideoManagerRoot() != null;
        }

        [MenuItem("GameObject/VideoRBI/Video Sources/Add AVPro 360p Low-Latency Source", false, 405)]
        public static void AddAVProSource360LL()
        {
            AddVideoSource("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Video Sources/AVPro360LL.prefab", GetVideoManagerRoot());
        }

        [MenuItem("GameObject/VideoRBI/Audio Profiles/Default Profile", true, 230)]
        public static bool AddDefaultProfileTest()
        {
            return GetAudioManagerRoot() != null;
        }

        [MenuItem("GameObject/VideoRBI/Audio Profiles/Default Profile", false, 230)]
        public static void AddDefaultProfile()
        {
            AddAudioProfile("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Audio Groups/Default.prefab", GetAudioManagerRoot());
        }

        [MenuItem("GameObject/VideoRBI/Audio Profiles/Global Profile", true, 231)]
        public static bool AddGlobalProfileTest()
        {
            return GetAudioManagerRoot() != null;
        }

        [MenuItem("GameObject/VideoRBI/Audio Profiles/Global Profile", false, 231)]
        public static void AddGlobalProfile()
        {
            AddAudioProfile("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Audio Groups/Global.prefab", GetAudioManagerRoot());
        }

        [MenuItem("GameObject/VideoRBI/Audio Profiles/Stereo Profile", true, 232)]
        public static bool AddStereoProfileTest()
        {
            return GetAudioManagerRoot() != null;
        }

        [MenuItem("GameObject/VideoRBI/Audio Profiles/Stereo Profile", false, 232)]
        public static void AddStereoProfile()
        {
            AddAudioProfile("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Audio Groups/Stereo.prefab", GetAudioManagerRoot());
        }

        [MenuItem("GameObject/VideoRBI/Audio Profiles/ARC - 5.1 Profile", true, 300)]
        public static bool AddARCProfileTest()
        {
            return GetAudioManagerRoot() != null;
        }

        [MenuItem("GameObject/VideoRBI/Audio Profiles/ARC - 5.1 Profile", false, 300)]
        public static void AddARCProfile()
        {
            AddAudioProfile("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Audio Groups/ARC.prefab", GetAudioManagerRoot());
        }

        [MenuItem("GameObject/VideoRBI/Audio Profiles/Default + AudioDMX Profile", true, 301)]
        public static bool AddAudioDMXProfileTest()
        {
            return GetAudioManagerRoot() != null;
        }

        [MenuItem("GameObject/VideoRBI/Audio Profiles/Default + AudioDMX Profile", false, 301)]
        public static void AddAudioDMXProfile()
        {
            AddAudioProfile("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Audio Groups/Default AudioDMX.prefab", GetAudioManagerRoot());
        }

        [MenuItem("GameObject/VideoRBI/Playlists and URL Sources/Source Manager", false, 240)]
        public static void AddSourceManagerToScene()
        {
            AddSourceManagerToScene(false);
        }

        public static void AddSourceManagerToScene(bool replace)
        {
            Undo.SetCurrentGroupName("Add URL Source Manager");
            int undoGroup = Undo.GetCurrentGroup();

            RBIVideoPlayer vp = GetVideoPlayer();
            if (vp)
            {
                GameObject managerObj = MenuUtil.AddPrefabToObject("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Component/Source Manager.prefab", vp.transform);
                if (vp is SyncPlayer && (!vp.SourceManager || replace))
                {
                    Undo.RecordObject(vp, "Set SourceManager Reference");
                    vp.sourceManager = managerObj.GetComponent<SourceManager>();

                    EditorUtility.SetDirty(vp);
                }
            }
            else
                MenuUtil.AddPrefabToScene("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Component/Source Manager.prefab");

            Undo.CollapseUndoOperations(undoGroup);
        }

        [MenuItem("GameObject/VideoRBI/Playlists and URL Sources/Playlist", false, 340)]
        public static void AddPlaylistToScene()
        {
            Undo.SetCurrentGroupName("Add Playlist");
            int undoGroup = Undo.GetCurrentGroup();

            RBIVideoPlayer vp = GetVideoPlayer();
            if (vp)
            {
                Transform target = vp.transform;
                if (vp.SourceManager)
                    target = vp.SourceManager.transform;

                GameObject playlistObj = MenuUtil.AddPrefabToObject("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Component/Playlist.prefab", target);
                if (vp is SyncPlayer && vp.SourceManager)
                {
                    Undo.RecordObject(vp.SourceManager, "Append Playlist");
                    vp.SourceManager.sources = vp.SourceManager.sources.Append(playlistObj.GetComponent<Playlist>()).ToArray();

                    EditorUtility.SetDirty(vp.SourceManager);
                }
            } else
                MenuUtil.AddPrefabToScene("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Component/Playlist.prefab");

            Undo.CollapseUndoOperations(undoGroup);
        }

        [MenuItem("GameObject/VideoRBI/Playlists and URL Sources/Playlist Data", false, 341)]
        public static void AddPlaylistDataToScene()
        {
            AddPlaylistDataToScene(false);
        }

        public static void AddPlaylistDataToScene(bool replace)
        {
            Undo.SetCurrentGroupName("Add Playlist Data");
            int undoGroup = Undo.GetCurrentGroup();

            PlaylistCatalog catalog = MenuUtil.GetObjectOrParent<PlaylistCatalog>();
            if (catalog)
            {
                AddPlaylistData(catalog);
                Undo.CollapseUndoOperations(undoGroup);
                return;
            }

            Playlist playlist = MenuUtil.GetObjectOrParent<Playlist>();
            if (playlist)
            {
                AddPlaylistData(playlist, replace);
                Undo.CollapseUndoOperations(undoGroup);
                return;
            }

            RBIVideoPlayer vp = GetVideoPlayer();
            if (vp)
            {
                AddPlaylistData(vp, replace);
                Undo.CollapseUndoOperations(undoGroup);
                return;
            }

            MenuUtil.AddPrefabToScene("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Component/PlaylistData.prefab");
            Undo.CollapseUndoOperations(undoGroup);
        }

        static void AddPlaylistData(PlaylistCatalog catalog)
        {
            GameObject obj = MenuUtil.AddPrefabToObject("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Component/PlaylistData.prefab", catalog.transform);

            Undo.RecordObject(catalog, "Update Catalog");
            catalog.playlists = catalog.playlists.Append(obj.GetComponent<PlaylistData>()).ToArray();
            EditorUtility.SetDirty(catalog);
        }

        static void AddPlaylistData(Playlist playlist, bool replace)
        {
            if (playlist.playlistCatalog)
            {
                AddPlaylistData(playlist.playlistCatalog);
                return;
            }

            GameObject obj = MenuUtil.AddPrefabToObject("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Component/PlaylistData.prefab", playlist.transform);
            if (playlist.playlistData == null || replace)
            {
                Undo.RecordObject(playlist, "Update Playlist");
                playlist.playlistData = obj.GetComponent<PlaylistData>();
                EditorUtility.SetDirty(playlist);
            }
        }

        static void AddPlaylistData(RBIVideoPlayer vp, bool replace)
        {
            if (vp is SyncPlayer && vp.SourceManager)
            {
                Playlist found = vp.SourceManager.sources.FirstOrDefault(s => s is Playlist) as Playlist;
                if (found)
                {
                    AddPlaylistData(found, replace);
                    return;
                }
            }

            MenuUtil.AddPrefabToObject("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Component/PlaylistData.prefab", vp.transform);
        }

        [MenuItem("GameObject/VideoRBI/Playlists and URL Sources/Playlist Catalog", false, 342)]
        public static void AddPlaylistCatalogToScene()
        {
            AddPlaylistCatalogToScene(false);
        }

        public static void AddPlaylistCatalogToScene(bool replace)
        {
            Undo.SetCurrentGroupName("Add Playlist Catalog");
            int undoGroup = Undo.GetCurrentGroup();

            Transform parent = null;
            Playlist playlist = MenuUtil.GetObjectOrParent<Playlist>();
            if (!playlist)
            {
                RBIVideoPlayer vp = GetVideoPlayer();
                if (vp)
                {
                    parent = vp.transform;
                    if (vp is SyncPlayer && vp.SourceManager)
                    {
                        Playlist found = vp.SourceManager.sources.FirstOrDefault(s => s is Playlist) as Playlist;
                        if (found)
                            playlist = found;
                    }
                }
            }

            if (playlist)
                parent = playlist.transform;

            if (parent)
            {
                GameObject obj = MenuUtil.AddPrefabToObject("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Component/PlaylistCatalog.prefab", parent);
                PlaylistCatalog catalog = obj.GetComponent<PlaylistCatalog>();
                if (playlist)
                {
                    if (playlist.playlistCatalog == null || replace)
                    {
                        Undo.RecordObject(playlist, "Update Playlist");
                        playlist.playlistCatalog = catalog;
                        EditorUtility.SetDirty(playlist);
                    }
                    if (playlist.playlistData)
                    {
                        Undo.RecordObject(catalog, "Update Catalog");
                        catalog.playlists = catalog.playlists.Append(playlist.playlistData).ToArray();
                        EditorUtility.SetDirty(catalog);
                    }
                }

                Undo.CollapseUndoOperations(undoGroup);
                return;
            }

            MenuUtil.AddPrefabToScene("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Component/PlaylistCatalog.prefab");
            Undo.CollapseUndoOperations(undoGroup);
        }

        [MenuItem("GameObject/VideoRBI/Playlists and URL Sources/Queue", false, 343)]
        public static void AddQueueToScene()
        {
            Undo.SetCurrentGroupName("Add Queue");
            int undoGroup = Undo.GetCurrentGroup();

            RBIVideoPlayer vp = GetVideoPlayer();
            if (vp)
            {
                Transform target = vp.transform;
                if (vp.SourceManager)
                    target = vp.SourceManager.transform;

                GameObject playlistObj = MenuUtil.AddPrefabToObject("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Component/Queue.prefab", target);
                if (vp is SyncPlayer && vp.SourceManager)
                {
                    Undo.RecordObject(vp.SourceManager, "Append Queue");
                    vp.SourceManager.sources = vp.SourceManager.sources.Append(playlistObj.GetComponent<PlaylistQueue>()).ToArray();
                    EditorUtility.SetDirty(vp.SourceManager);
                }
            }
            else
                MenuUtil.AddPrefabToScene("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Component/Queue.prefab");

            Undo.CollapseUndoOperations(undoGroup);
        }

        [MenuItem("GameObject/VideoRBI/Components/Access Control", false, 250)]
        public static void AddAccessControlToScene()
        {
            AddAccessControlToScene(false);
        }

        public static void AddAccessControlToScene(bool replace)
        {
            Undo.SetCurrentGroupName("Add Access Control");
            int undoGroup = Undo.GetCurrentGroup();

            RBIVideoPlayer vp = GetVideoPlayer();
            if (vp)
            {
                GameObject playlistObj = CommonMenu.CreateAccessControl(vp.transform);
                if (vp is SyncPlayer && (((SyncPlayer)vp).accessControl == null || replace))
                {
                    Undo.RecordObject(vp, "Set Access Control");
                    ((SyncPlayer)vp).accessControl = playlistObj.GetComponent<AccessControl>();
                    EditorUtility.SetDirty(vp);
                }
            }
            else
                Selection.activeObject = CommonMenu.CreateAccessControl(null);

            Undo.CollapseUndoOperations(undoGroup);
        }

        [MenuItem("GameObject/VideoRBI/Components/URL Remapper", false, 251)]
        public static void AddUrlRemapperToScene()
        {
            AddUrlRemapperToScene(false);
        }

        public static void AddUrlRemapperToScene(bool replace)
        {
            Undo.SetCurrentGroupName("Add URL Remapper");
            int undoGroup = Undo.GetCurrentGroup();

            RBIVideoPlayer vp = GetVideoPlayer();
            if (vp)
            {
                GameObject playlistObj = MenuUtil.AddPrefabToObject("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Component/URL Remapper.prefab", vp.transform);
                if (vp is SyncPlayer && (((SyncPlayer)vp).urlRemapper == null || replace))
                {
                    Undo.RecordObject(vp, "Set URL Remapper");
                    ((SyncPlayer)vp).urlRemapper = playlistObj.GetComponent<UrlRemapper>();
                    EditorUtility.SetDirty(vp);
                }
            }
            else
                MenuUtil.AddPrefabToScene("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Component/URL Remapper.prefab");

            Undo.CollapseUndoOperations(undoGroup);
        }

        [MenuItem("GameObject/VideoRBI/Components/URL Info Resolver", false, 252)]
        public static void AddUrlInfoResolverToScene()
        {
            AddUrlInfoResolverToScene(false);
        }

        public static void AddUrlInfoResolverToScene(bool replace)
        {
            Undo.SetCurrentGroupName("Add URL Info Resolver");
            int undoGroup = Undo.GetCurrentGroup();

            RBIVideoPlayer vp = GetVideoPlayer();
            if (vp)
            {
                GameObject resolverObj = MenuUtil.AddPrefabToObject("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Component/URL Info Resolver.prefab", vp.transform);
                if (vp is SyncPlayer && (((SyncPlayer)vp).urlInfoResolver == null || replace))
                {
                    Undo.RecordObject(vp, "Set URL Info Resolver");
                    ((SyncPlayer)vp).urlInfoResolver = resolverObj.GetComponent<UrlInfoResolver>();
                    EditorUtility.SetDirty(vp);
                }
            }
            else
                MenuUtil.AddPrefabToScene("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Component/URL Info Resolver.prefab");

            Undo.CollapseUndoOperations(undoGroup);
        }

        [MenuItem("GameObject/VideoRBI/Components/Audio Ring", false, 255)]
        public static void AddAudioRingMenu()
        {
            RBIVideoPlayer vp = GetVideoPlayer();
            if (!vp)
            {
                EditorUtility.DisplayDialog("VideoRBI", "Select a VideoRBI player in the Hierarchy first.", "OK");
                return;
            }
            GameObject ring = AddAudioRing(vp);
            if (ring)
            {
                OfferAudioLink(vp);
                EditorGUIUtility.PingObject(ring);
            }
        }

        const string AudioLinkAddMenu = "Tools/AudioLink/Add AudioLink Prefab to Scene";

        /// <summary>The scene's AudioLink, or null when there isn't one.</summary>
        public static UdonBehaviour FindAudioLink()
        {
            return RBIUdon.FindExternal(null, "AudioLink");
        }

        /// <summary>True when some VideoRBI Audio Manager in the scene feeds AudioLink.</summary>
        public static bool IsAudioLinkFed()
        {
            foreach (AudioManager manager in Object.FindObjectsOfType<AudioManager>(true))
                if (manager && manager.audioLinkSystem)
                    return true;
            return false;
        }

        /// <summary>
        /// Gets the audio ring moving: adds AudioLink to the scene when the AudioLink package is installed and
        /// the scene has none, then links it to this player's Audio Manager, unless another Audio Manager
        /// already feeds it (two would fight over it). Returns true when the ring will follow the music.
        /// </summary>
        public static bool SetUpAudioLink(RBIVideoPlayer vp)
        {
            UdonBehaviour audioLink = FindAudioLink();
            if (!audioLink)
            {
                if (!EditorApplication.ExecuteMenuItem(AudioLinkAddMenu))
                {
                    Debug.LogWarning("[VideoRBI] AudioLink isn't installed, so the audio ring can't follow the music. Add the AudioLink package in the VRChat Creator Companion.");
                    return false;
                }
                audioLink = FindAudioLink();
                if (!audioLink)
                    return false;
            }

            if (IsAudioLinkFed())
                return true;

            AudioManager manager = vp ? vp.GetComponentInChildren<AudioManager>(true) : null;
            if (!manager)
            {
                Debug.LogWarning("[VideoRBI] This player has no Audio Manager, so it can't feed AudioLink. Use a Sync Video Player for the audio ring.");
                return false;
            }

            Undo.RecordObject(manager, "Link AudioLink");
            manager.audioLinkSystem = audioLink;
            EditorUtility.SetDirty(manager);
            if (PrefabUtility.IsPartOfPrefabInstance(manager))
                PrefabUtility.RecordPrefabInstancePropertyModifications(manager);
            Debug.Log($"[VideoRBI] Linked AudioLink to {vp.name}'s Audio Manager: the audio ring now follows the music.");
            return true;
        }

        /// <summary>Asks before adding AudioLink to the scene; links it straight away when it's already there.</summary>
        public static void OfferAudioLink(RBIVideoPlayer vp)
        {
            if (!vp)
                return;
            if (FindAudioLink())
            {
                SetUpAudioLink(vp);
                return;
            }
            if (EditorUtility.DisplayDialog("VideoRBI",
                "The audio ring follows the music through AudioLink, and this scene doesn't have AudioLink yet. " +
                "Add it and link it to this player?", "Add AudioLink", "Not now"))
                SetUpAudioLink(vp);
        }

        /// <summary>
        /// Adds the audio ring overlay to a player's main screen: a quad, hidden until an audio-only
        /// stream plays, whose bars follow AudioLink. Returns the existing ring if there is one.
        /// </summary>
        public static GameObject AddAudioRing(RBIVideoPlayer vp)
        {
            if (!vp)
                return null;

            ScreenManager sm = vp.GetComponentInChildren<ScreenManager>(true);
            if (!sm)
                return null;

            if (sm.audioOnlyObjects != null)
            {
                foreach (GameObject existing in sm.audioOnlyObjects)
                    if (existing && existing.name == "Audio Ring")
                        return existing;
            }

            MeshRenderer screen = null;
            if (sm.propMeshList != null)
            {
                foreach (MeshRenderer r in sm.propMeshList)
                    if (r) { screen = r; break; }
            }
            if (!screen)
            {
                Debug.LogWarning("[VideoRBI] Couldn't find this player's screen to add the audio ring to.");
                return null;
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.edx-x11.videorbi/Runtime/Materials/AudioRing.mat");

            Undo.SetCurrentGroupName("Add Audio Ring");
            int undoGroup = Undo.GetCurrentGroup();

            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            ring.name = "Audio Ring";
            Undo.RegisterCreatedObjectUndo(ring, "Add Audio Ring");
            Undo.SetTransformParent(ring.transform, screen.transform, "Parent Audio Ring");
            ring.transform.localPosition = new Vector3(0, 0, -0.002f);
            ring.transform.localRotation = Quaternion.identity;
            ring.transform.localScale = Vector3.one;
            ring.layer = screen.gameObject.layer;

            MeshRenderer mr = ring.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            ring.SetActive(false);

            Undo.RecordObject(sm, "Register Audio Ring");
            GameObject[] list = sm.audioOnlyObjects ?? new GameObject[0];
            GameObject[] grown = new GameObject[list.Length + 1];
            list.CopyTo(grown, 0);
            grown[list.Length] = ring;
            sm.audioOnlyObjects = grown;
            EditorUtility.SetDirty(sm);
            if (PrefabUtility.IsPartOfPrefabInstance(sm))
                PrefabUtility.RecordPrefabInstancePropertyModifications(sm);

            Undo.CollapseUndoOperations(undoGroup);
            return ring;
        }

        [MenuItem("GameObject/VideoRBI/Components/Dependent Source", false, 253)]
        public static void AddDependentSourceToScene()
        {
            Undo.SetCurrentGroupName("Add Dependent Source");
            int undoGroup = Undo.GetCurrentGroup();

            RBIVideoPlayer vp = GetVideoPlayer();
            if (vp)
            {
                GameObject playlistObj = MenuUtil.AddPrefabToObject("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Component/Dependent Source.prefab", vp.transform);
                if (vp is LocalPlayer && ((LocalPlayer)vp).urlRemapper == null)
                {
                    Undo.RecordObject(vp, "Set Dependent Source");
                    ((LocalPlayer)vp).dependentSource = playlistObj.GetComponent<DependentSource>();
                    EditorUtility.SetDirty(vp);
                }
            }
            else
                MenuUtil.AddPrefabToScene("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Component/Dependent Source.prefab");

            Undo.CollapseUndoOperations(undoGroup);
        }

        [MenuItem("GameObject/VideoRBI/Components/Sync Playback Zone", false, 254)]
        public static void AddSyncPlaybackZoneToScene()
        {
            AddSyncPlaybackZoneToScene(false);
        }

        public static void AddSyncPlaybackZoneToScene(bool replace)
        {
            Undo.SetCurrentGroupName("Add Sync Playback Zone");
            int undoGroup = Undo.GetCurrentGroup();

            RBIVideoPlayer vp = GetVideoPlayer();
            if (vp)
            {
                GameObject playlistObj = MenuUtil.AddPrefabToObject("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Component/SyncPlaybackZone.prefab", vp.transform);
                if (vp is SyncPlayer && (((SyncPlayer)vp).trackedZoneTrigger == null || replace))
                {
                    Undo.RecordObject(vp, "Set Dependent Source");
                    ((SyncPlayer)vp).trackedZoneTrigger = playlistObj.GetComponent<TrackedZoneTrigger>();
                    EditorUtility.SetDirty(vp);
                }
            }
            else
                MenuUtil.AddPrefabToScene("Packages/com.edx-x11.videorbi/Runtime/Prefabs/Component/SyncPlaybackZone.prefab");

            Undo.CollapseUndoOperations(undoGroup);
        }

        [MenuItem("Tools/VideoRBI/Repair Prefabs in Scene", false, 1100)]
        public static void Repair()
        {
            Debug.Log("Starting automated repair");
            GameObject[] roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
            foreach (GameObject root in roots)
            {
                RepairHierarchy<ScreenManager>(root);
                RepairHierarchy<AudioManager>(root);
                RepairHierarchy<VideoManager>(root);
                RepairHierarchy<VideoSource>(root);
                RepairHierarchy<VideoSourceAudioGroup>(root);
                RepairHierarchy<AudioChannelGroup>(root);
                RepairHierarchy<AudioChannel>(root);
                RepairHierarchy<SyncPlayer>(root);
                RepairHierarchy<LocalPlayer>(root);
                RepairHierarchy<PlayerControls>(root);
                RepairHierarchy<LocalControlsSlim>(root);

                VideoSourcePreprocess.ProcessHierarchy(root.transform);
            }
        }

        public static void RepairHierarchy<T>(GameObject root) where T : UdonSharpBehaviour
        {
            T[] coms = root.GetComponentsInChildren<T>();
            foreach (T com in coms)
            {
                UdonBehaviour backing = (UdonBehaviour)typeof(UdonSharpBehaviour).GetField("_udonSharpBackingUdonBehaviour", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(com);
                if (backing == null && PrefabUtility.IsPartOfPrefabInstance(com))
                {
                    SerializedObject so = new SerializedObject(com);
                    SerializedProperty prop = so.FindProperty("_udonSharpBackingUdonBehaviour");
                    Debug.Log($"Found missing backing behaviour on component {com}, attempting to fix");
                    PrefabUtility.RevertPropertyOverride(prop, InteractionMode.AutomatedAction);
                    if (prop.objectReferenceValue != null)
                        Debug.Log("Restored missing reference");
                }
            }
        }

        public static Transform GetVideoManagerRoot()
        {
            return MenuUtil.GetComponentRoot<RBIVideoPlayer, VideoManager>();
        }

        public static Transform GetAudioManagerRoot()
        {
            return MenuUtil.GetComponentRoot<RBIVideoPlayer, AudioManager>();
        }

        public static RBIVideoPlayer GetVideoPlayer()
        {
            return MenuUtil.GetObjectOrParent<RBIVideoPlayer>();
        }

        public static void AddVideoSource(string path, Transform parent)
        {
            Undo.SetCurrentGroupName("Add Video Source");
            int undoGroup = Undo.GetCurrentGroup();

            GameObject source = MenuUtil.AddPrefabToObject(path, parent);
            if (!source)
                return;

            RBIVideoPlayer player = source.GetComponentInParent<RBIVideoPlayer>();
            if (!player)
                return;

            VideoComponentUpdater.UpdateComponents(player);

            Undo.CollapseUndoOperations(undoGroup);
        }

        public static void AddAudioProfile(string path, Transform parent)
        {
            Undo.SetCurrentGroupName("Add Audio Profile");
            int undoGroup = Undo.GetCurrentGroup();

            GameObject source = MenuUtil.AddPrefabToObject(path, parent);
            if (!source)
                return;

            RBIVideoPlayer player = source.GetComponentInParent<RBIVideoPlayer>();
            if (!player)
                return;

            VideoComponentUpdater.UpdateComponents(player);

            Undo.CollapseUndoOperations(undoGroup);
        }
    }
}
