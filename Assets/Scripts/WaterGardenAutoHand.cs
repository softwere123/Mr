using System;
using System.Reflection;
using UnityEngine;

namespace MR
{
    // Auto Hand is optional. Resolve its public API once, without a dependency on the paid assembly.
    internal sealed class WaterGardenAutoHand
    {
        private readonly Action<Ray, bool, bool> point;
        private readonly Action cancel;
        private readonly Component hand;
        private readonly Type grabbableType;
        private readonly MethodInfo grab;
        private readonly Action release;
        private readonly Action forceRelease;
        private readonly Transform follow;
        private Component plant;
        private Rigidbody body;
        private Ray ray;
        private bool releasing;

        public bool Held { get; private set; }

        public WaterGardenAutoHand(GameObject prefab, Transform parent, Action<Ray, bool, bool> point, Action cancel)
        {
            this.point = point;
            this.cancel = cancel;
            var type = Type.GetType("Autohand.Hand, AutoHandAssembly", true);
            grabbableType = Type.GetType("Autohand.Grabbable, AutoHandAssembly", true);
            follow = new GameObject("Tracked right hand").transform;
            follow.SetParent(parent, false);
            var instance = UnityEngine.Object.Instantiate(prefab, parent);
            hand = instance.GetComponent(type);
            type.GetField("follow").SetValue(hand, follow);
            type.GetField("usingHighlight").SetValue(hand, false);
            grab = type.GetMethod("ForceGrab", new[] { grabbableType, typeof(bool) });
            release = (Action)Delegate.CreateDelegate(typeof(Action), hand, "Release");
            forceRelease = (Action)Delegate.CreateDelegate(typeof(Action), hand, "ForceReleaseGrab");
            Listen("OnGrabbed", OnGrabbed);
            Listen("OnReleased", OnReleased);
            Listen("OnForcedRelease", OnInterrupted);
            Listen("OnGrabJointBreak", OnInterrupted);
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>())
                renderer.enabled = false;
        }

        private void Listen(string name, Action<Component, Component> handler)
        {
            var signal = hand.GetType().GetEvent(name);
            signal.AddEventHandler(hand, Delegate.CreateDelegate(signal.EventHandlerType, handler.Target, handler.Method));
        }

        public void Grab(Transform item, Ray pointer)
        {
            SetPose(pointer);
            plant = item.GetComponent(grabbableType);
            if (!plant)
            {
                body = item.gameObject.AddComponent<Rigidbody>();
                body.useGravity = false;
                var collider = item.gameObject.AddComponent<CapsuleCollider>();
                collider.center = Vector3.up * .09f;
                collider.radius = .06f;
                collider.height = .18f;
                plant = item.gameObject.AddComponent(grabbableType);
                grabbableType.GetField("parentOnGrab").SetValue(plant, false);
                grabbableType.GetField("throwPower").SetValue(plant, 0f);
                grabbableType.GetField("instantGrab").SetValue(plant, true);
            }
            body = item.GetComponent<Rigidbody>();
            body.isKinematic = false;
            Physics.SyncTransforms();
            grab.Invoke(hand, new object[] { plant, false });
            if (!Held) body.isKinematic = true;
        }

        private void SetPose(Ray pointer)
        {
            ray = pointer;
            follow.SetPositionAndRotation(ray.origin, Quaternion.LookRotation(ray.direction));
        }

        public void Update(Ray pointer, bool closed)
        {
            SetPose(pointer);
            if (closed)
                point(ray, false, false);
            else
            {
                releasing = true;
                release();
                releasing = false;
            }
        }

        private void OnGrabbed(Component source, Component item)
        {
            if (source != hand || item != plant || Held) return;
            Held = true;
            point(ray, true, false);
        }

        private void OnReleased(Component source, Component item)
        {
            if (source != hand || item != plant || !Held) return;
            Held = false;
            body.isKinematic = true;
            if (releasing) point(ray, false, true);
            else cancel();
        }

        private void OnInterrupted(Component source, Component item)
        {
            if (source != hand || item != plant || !Held) return;
            Held = false;
            cancel();
            body.isKinematic = true;
        }

        public void Cancel()
        {
            if (!Held) return;
            Held = false;
            forceRelease();
            body.isKinematic = true;
        }
    }
}
