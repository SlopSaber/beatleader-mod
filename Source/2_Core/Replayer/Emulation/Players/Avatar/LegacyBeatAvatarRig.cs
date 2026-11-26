#if LEGATO_BEFORE_MULTIPLAYER
using System;
using BeatLeader.Models;
using UnityEngine;

namespace BeatLeader.Replayer.Emulation {
    internal sealed class LegacyBeatAvatarRig {
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private readonly MaterialPropertyBlock _colors = new();
        private readonly Renderer _face;
        private readonly Renderer _hair;
        private readonly Renderer _hairTrim;
        private readonly Renderer _leftEye;
        private readonly Renderer _rightEye;
        private readonly Renderer _glasses;
        private readonly Renderer _beard;
        private readonly Renderer _mouth;
        private readonly Renderer _leftGlove;
        private readonly Renderer _rightGlove;
        private readonly Renderer _jacket;
        private readonly Renderer _collar;
        private readonly Renderer _detail;

        internal Transform Head { get; }
        internal Transform Body { get; }
        internal Transform LeftHand { get; }
        internal Transform RightHand { get; }

        internal LegacyBeatAvatarRig(Transform root) {
            Head = CreateJoint(root, "Head", new Vector3(0f, 1.47f, 0f));
            Body = CreateJoint(root, "Torso", new Vector3(0f, 1.09f, 0f));
            LeftHand = CreateJoint(root, "Left hand", new Vector3(-0.4f, 0.93f, 0.13f));
            RightHand = CreateJoint(root, "Right hand", new Vector3(0.4f, 0.93f, 0.13f));

            _face = CreatePart(Head, "Face", PrimitiveType.Sphere, new Vector3(0f, 0.01f, 0f), new Vector3(0.29f, 0.34f, 0.27f));
            _hair = CreatePart(Head, "Headwear", PrimitiveType.Cube, new Vector3(0f, 0.143f, -0.014f), new Vector3(0.28f, 0.1f, 0.26f));
            _hairTrim = CreatePart(Head, "Headwear trim", PrimitiveType.Cube, new Vector3(0f, 0.116f, 0.119f), new Vector3(0.28f, 0.027f, 0.065f));
            _leftEye = CreatePart(Head, "Left eye", PrimitiveType.Sphere, new Vector3(-0.061f, 0.036f, 0.119f), new Vector3(0.036f, 0.05f, 0.025f));
            _rightEye = CreatePart(Head, "Right eye", PrimitiveType.Sphere, new Vector3(0.061f, 0.036f, 0.119f), new Vector3(0.036f, 0.05f, 0.025f));
            _glasses = CreatePart(Head, "Eyewear", PrimitiveType.Cube, new Vector3(0f, 0.034f, 0.126f), new Vector3(0.212f, 0.031f, 0.032f));
            _beard = CreatePart(Head, "Facial hair", PrimitiveType.Sphere, new Vector3(0f, -0.095f, 0.049f), new Vector3(0.164f, 0.11f, 0.13f));
            _mouth = CreatePart(Head, "Mouth", PrimitiveType.Sphere, new Vector3(0f, -0.054f, 0.127f), new Vector3(0.08f, 0.02f, 0.013f));

            _jacket = CreatePart(Body, "Jacket", PrimitiveType.Capsule, Vector3.zero, new Vector3(0.43f, 0.25f, 0.24f));
            _collar = CreatePart(Body, "Collar", PrimitiveType.Cylinder, new Vector3(0f, 0.211f, 0f), new Vector3(0.22f, 0.027f, 0.188f));
            _detail = CreatePart(Body, "Jacket detail", PrimitiveType.Cube, new Vector3(0.075f, 0.052f, 0.115f), new Vector3(0.105f, 0.033f, 0.018f));
            _leftGlove = CreatePart(LeftHand, "Left glove", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.13f, 0.16f, 0.12f));
            _rightGlove = CreatePart(RightHand, "Right glove", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.13f, 0.16f, 0.12f));
        }

        internal void ApplyAppearance(AvatarData data) {
            var face = Color.Lerp(new Color(0.92f, 0.69f, 0.53f), new Color(0.36f, 0.22f, 0.16f), Style(data.skinColorId));
            Tint(_face, face);

            var headwear = data.headTop;
            _hair.enabled = _hairTrim.enabled = HasModel(headwear);
            _hair.transform.localScale = new Vector3(0.28f, Mathf.Lerp(0.048f, 0.14f, Style(headwear?.modelId)), 0.26f);
            Tint(_hair, headwear?.primaryColor, Color.black);
            Tint(_hairTrim, headwear?.secondaryColor, Color.gray);

            var eyeHeight = Mathf.Lerp(0.03f, 0.058f, Style(data.eyes?.modelId));
            _leftEye.transform.localScale = _rightEye.transform.localScale = new Vector3(0.036f, eyeHeight, 0.025f);
            Tint(_leftEye, Color.black);
            Tint(_rightEye, Color.black);
            _glasses.enabled = HasModel(data.glasses);
            _glasses.transform.localScale = new Vector3(0.212f, Mathf.Lerp(0.023f, 0.065f, Style(data.glasses?.modelId)), 0.032f);
            Tint(_glasses, data.glasses?.primaryColor, Color.gray);
            _beard.enabled = HasModel(data.facialHair);
            _beard.transform.localScale = new Vector3(0.164f, Mathf.Lerp(0.055f, 0.145f, Style(data.facialHair?.modelId)), 0.13f);
            Tint(_beard, data.facialHair?.primaryColor, Color.black);
            _mouth.transform.localScale = new Vector3(Mathf.Lerp(0.045f, 0.105f, Style(data.mouth?.modelId)), 0.02f, 0.013f);
            Tint(_mouth, new Color(0.32f, 0.09f, 0.12f));

            var hand = data.hands;
            var handScale = new Vector3(0.13f, Mathf.Lerp(0.125f, 0.19f, Style(hand?.modelId)), 0.12f);
            _leftGlove.transform.localScale = _rightGlove.transform.localScale = handScale;
            Tint(_leftGlove, hand?.primaryColor, face);
            Tint(_rightGlove, hand?.primaryColor, face);
            _jacket.transform.localScale = new Vector3(Mathf.Lerp(0.39f, 0.48f, Style(data.clothes?.modelId)), 0.25f, 0.24f);
            Tint(_jacket, data.clothes?.primaryColor, new Color(0.19f, 0.22f, 0.27f));
            Tint(_collar, data.clothes?.secondaryColor, Color.white);
            Tint(_detail, data.clothes?.detailColor, Color.magenta);
        }

        internal void FollowHead() {
            Body.localPosition = Head.localPosition - Vector3.up * 0.38f;
            Vector3 forward = Head.localRotation * Vector3.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude > 0.001f) {
                Body.localRotation = Quaternion.LookRotation(forward, Vector3.up);
            }
        }

        private void Tint(Renderer part, SerializableColor? color, Color fallback) {
            Color value = color.HasValue ? (Color)color.Value : fallback;
            Tint(part, value.a > 0f ? value : fallback);
        }

        private void Tint(Renderer part, Color color) {
            _colors.SetColor(ColorId, color);
            part.SetPropertyBlock(_colors);
        }

        private static bool HasModel(AvatarPartSettings? part) {
            var id = part?.modelId;
            return !string.IsNullOrWhiteSpace(id) && !string.Equals(id, "None", StringComparison.OrdinalIgnoreCase);
        }

        private static float Style(string? id) {
            if (string.IsNullOrEmpty(id)) return 0.5f;
            unchecked {
                uint hash = 2166136261u;
                foreach (char character in id) hash = (hash ^ character) * 16777619u;
                return (hash & 0xffffu) / 65535f;
            }
        }

        private static Transform CreateJoint(Transform parent, string name, Vector3 position) {
            var joint = new GameObject(name) { layer = parent.gameObject.layer }.transform;
            joint.SetParent(parent, false);
            joint.localPosition = position;
            return joint;
        }

        private static Renderer CreatePart(Transform parent, string name, PrimitiveType shape, Vector3 position, Vector3 scale) {
            var part = GameObject.CreatePrimitive(shape);
            part.name = name;
            part.layer = parent.gameObject.layer;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            var collider = part.GetComponent<Collider>();
            collider.enabled = false;
            UnityEngine.Object.Destroy(collider);
            return part.GetComponent<Renderer>();
        }
    }
}
#endif
