#if !LEGATO_BEFORE_MULTIPLAYER
using System.Linq;
using System.Threading.Tasks;
using BeatLeader.Utils;
using IPA.Utilities;
#if !BEAT_SABER_1_29_0
using BeatSaber.AvatarCore;
#endif
#if !BEAT_SABER_1_29_0
using BeatSaber.BeatAvatarAdapter;
#endif
#if !BEAT_SABER_1_29_0
using BeatSaber.BeatAvatarAdapter.AvatarEditor;
#endif
using Zenject;
#endif
using UnityEngine;

namespace BeatLeader.Replayer.Emulation {
    public class BeatAvatarLoader : MonoBehaviour {

#if LEGATO_BEFORE_MULTIPLAYER
        public BeatAvatarController CreateGameplayAvatar(Transform? parent = null) =>
            CreateLegacyAvatar(parent, 1f, 10).AddComponent<BeatAvatarController>();

        public MenuBeatAvatarController CreateMenuAvatar(Transform? parent = null, float size = 1.2f) =>
            CreateLegacyAvatar(parent, size, 0).AddComponent<MenuBeatAvatarController>();

        private static GameObject CreateLegacyAvatar(Transform? parent, float size, int layer) {
            var avatar = new GameObject("BeatLeader Avatar") { layer = layer };
            avatar.transform.SetParent(parent, false);
            avatar.transform.localScale = size * Vector3.one;
            return avatar;
        }
#else
        #region Setup

#if !BEAT_SABER_1_29_0
        [Inject] private readonly AvatarSystemCollection _avatarSystemCollection = null!;
#endif
        [Inject] private readonly DiContainer _container = null!;

        private GameObject AvatarPrefab {
            get {
                if (!_avatarPrefab) {
                    _avatarPrefab = Resources
                        .FindObjectsOfTypeAll<AvatarTweenController>()
                        .First(static x => x && x.name == "AnimatedAvatar")
                        .gameObject;
                }
                return _avatarPrefab;
            }
        }

#if !BEAT_SABER_1_29_0
        private IAvatarSystem _avatarSystem = null!;
#endif
        private GameObject _avatarPrefab = null!;

        private void Awake() {
#if !BEAT_SABER_1_29_0
            var meta = _avatarSystemCollection.availableAvatarSystems[0];
            _avatarSystem = _avatarSystemCollection.GetAvatarSystem(meta);
#endif
        }

        #endregion

        #region CreateAvatar

        public BeatAvatarController CreateGameplayAvatar(Transform? parent = null) {
            var avatar = CreateAvatar(parent, 1f);
            ApplyCam2Shenanigans(avatar);

            avatar.GetComponent<Animator>().enabled = false;
            return avatar.AddComponent<BeatAvatarController>();
        }

        //TODO: Potential bug: at least one BeatAvatarEditorFlowCoordinator must be instantiated first
        public MenuBeatAvatarController CreateMenuAvatar(Transform? parent = null, float size = 1.2f) {
            var avatar = CreateAvatar(parent, size);
            return avatar.AddComponent<MenuBeatAvatarController>();
        }

        private GameObject CreateAvatar(Transform? parent, float size) {
            var avatar = Instantiate(AvatarPrefab, parent, false);
            var trans = avatar.transform;

            foreach (Transform child in trans) {
                child.localScale = Vector3.one;
            }

            trans.localPosition = Vector3.zero;
            trans.localScale = size * Vector3.one;
            trans.localRotation = Quaternion.identity;
            _container.InjectGameObject(avatar);

            // Forcibly enable to initiate Awake
            avatar.SetActive(true);
            avatar.name = "AnimatedAvatar (BL)";

            return avatar;
        }

        private static readonly int cullModeProp = Shader.PropertyToID("_CullMode");
        
        private static void ApplyCam2Shenanigans(GameObject avatar) {
            // For camera2 support
            foreach (var item in avatar.transform.GetChildren(false)) {
                if (item.name == "Eyes" && item.GetComponent<SpriteRenderer>() is { } renderer) {
                    renderer.material.SetInt(cullModeProp, 2);
                }
                
                item.gameObject.layer = 10;
            }
        }

        #endregion

        #region CreateEditor

        public async Task<BeatAvatarEditorFlowCoordinator> CreateEditorFlowCoordinator() {
#if BEAT_SABER_1_29_0
            var template = Resources.FindObjectsOfTypeAll<MainFlowCoordinator>().First()._editAvatarFlowCoordinator;
            var root = new GameObject("BeatLeaderAvatarEditor");
            root.SetActive(false);
            root.transform.SetParent(transform, false);
            try {
                // Keep the source hierarchy untouched and defer clone Awake until all local bindings exist.
                var flow = Instantiate(template, root.transform, false);
                var view = Instantiate(template._editAvatarViewController, root.transform, false);
                var colors = Instantiate(template._editColorViewController, root.transform, false);
                // Presentation must attach native views to a screen canvas before their Start callbacks.
                view.gameObject.SetActive(false);
                colors.gameObject.SetActive(false);
                var dataHost = new GameObject("AvatarData");
                dataHost.SetActive(false);
                dataHost.transform.SetParent(root.transform, false);
                var data = dataHost.AddComponent<AvatarDataModel>();
                var container = _container.CreateSubContainer();
                container.BindInstance(flow);
                container.BindInstance(view);
                container.BindInstance(colors);
                container.BindInstance(data);
                container.InjectGameObject(root);
                root.SetActive(true);
                return await Task.FromResult(flow);
            } catch {
                Destroy(root);
                throw;
            }
#else
            return (BeatAvatarEditorFlowCoordinator)await _avatarSystem.InstantiateAvatarEditorUI(_container);
#endif
        }

        #endregion
#endif
    }
}
