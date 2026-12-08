using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EventDispatcher
{
    public class EventDispatcher : MonoBehaviour
    {
        #region Singleton
        static EventDispatcher s_instance;
        // 场景关闭 / 应用退出时 OnDestroy 会置位。此期间绝不能在 Instance getter 里
        // 创建新的 GameObject，否则 Unity 会报：
        // "Some objects were not cleaned up when closing the scene. (Did you spawn new GameObjects from OnDestroy?)"
        static bool s_isDestroying = false;

        public static EventDispatcher Instance
        {
            get
            {
                // 销毁过程中仍返回原实例的 C# 引用，供其它组件在它们自己的
                // OnDestroy/OnDisable 里安全调用 RemoveListener 注销监听。
                // 关键：这里不 new GameObject，因此不会产生场景残留对象。
                if (s_isDestroying && !ReferenceEquals(s_instance, null))
                    return s_instance;

                // instance not exist, then create new one
                if (s_instance == null)
                {
                    // create new Gameobject, and add EventDispatcher component
                    GameObject singletonObject = new GameObject();
                    s_instance = singletonObject.AddComponent<EventDispatcher>();
                    singletonObject.name = "Singleton - EventDispatcher";
                    s_isDestroying = false;
                }
                return s_instance;
            }
            private set { }
        }

        public static bool HasInstance()
        {
            return !ReferenceEquals(s_instance, null) && s_instance != null;
        }

        void Awake()
        {
            // check if there's another instance already exist in scene
            if (!s_isDestroying && s_instance != null && s_instance.GetInstanceID() != this.GetInstanceID())
            {
                // Destroy this instances because already exist the singleton of EventsDispatcer
                Debug.Log("An instance of EventDispatcher already exist : " + s_instance.name + " So destroy this instance : " + name);
                Destroy(gameObject);
            }
            else
            {
                // set instance
                s_instance = this as EventDispatcher;
                // 新实例接管：重置销毁标志（支持再次进入 Play / 关闭 Domain Reload）
                s_isDestroying = false;
            }
        }


        void OnDestroy()
        {
            // 只有单例本身销毁时才处理（用 ReferenceEquals 避免 Unity 的 == null 重载误判）
            if (ReferenceEquals(s_instance, this))
            {
                ClearAllListener();
                // 不再把 s_instance 置 null：
                // 关闭场景时其它组件的 OnDestroy 还会访问 Instance 注销监听，
                // 保留引用 + 置位销毁标志可让 getter 直接返回该引用而不重建对象。
                // 下次进入 Play 时 Awake() 会把 s_instance 指向新实例并清除该标志。
                s_isDestroying = true;
            }
        }
        #endregion


        #region Fields
        /// Store all "listener"
        Dictionary<EventID, Action<object>> _listeners = new Dictionary<EventID, Action<object>>();
        #endregion


        #region Add Listeners, Post events, Remove listener

        /// <summary>
        /// Register to listen for eventID
        /// </summary>
        /// <param name="eventID">EventID that object want to listen</param>
        /// <param name="callback">Callback will be invoked when this eventID be raised</para	m>
        public void RegisterListener(EventID eventID, Action<object> callback)
        {
            // 销毁期静默：关闭场景时不再注册监听，避免残留引用
            if (s_isDestroying) return;
            // checking params
           // Debug.Assert(callback != null, "AddListener, event " + eventID.ToString() + "callback = null !!");
            //Debug.Assert(eventID != EventID.NONE, "RegisterListener, event = None !!");

            // check if listener exist in distionary
            if (_listeners.ContainsKey(eventID))
            {
                // add callback to our collection
                _listeners[eventID] += callback;
            }
            else
            {
                // add new key-value pair
                _listeners.Add(eventID, null);
                _listeners[eventID] += callback;
            }
        }

        /// <summary>
        /// Posts the event. This will notify all listener that register for this event
        /// </summary>
        /// <param name="eventID">EventID.</param>
        /// <param name="sender">Sender, in some case, the Listener will need to know who send this message.</param>
        /// <param name="param">Parameter. Can be anything (struct, class ...), Listener will make a cast to get the data</param>
        public void PostEvent(EventID eventID, object param = null)
        {
            // 销毁期静默：关闭场景时不再派发事件
            if (s_isDestroying) return;
            if (!_listeners.ContainsKey(eventID))
            {
                Debug.Log("No listeners for this event : " + eventID);
                return;
            }

            // posting event
            var callbacks = _listeners[eventID];
            // if there's no listener remain, then do nothing
            if (callbacks != null)
            {
                callbacks(param);
            }
            else
            {
                Debug.Log("PostEvent " + eventID + "but no listener remain, Remove this key");
                _listeners.Remove(eventID);
            }
        }

        /// <summary>
        /// Removes the listener. Use to Unregister listener
        /// </summary>
        /// <param name="eventID">EventID.</param>
        /// <param name="callback">Callback.</param>
        public void RemoveListener(EventID eventID, Action<object> callback)
        {
            // 销毁期静默：字典已清空，避免刷出 "not found key" 日志
            if (s_isDestroying) return;
            // checking params
            //Debug.Assert(callback != null, "RemoveListener, event " + eventID.ToString() + "callback = null !!");
            //Debug.Assert(eventID != EventID.NONE, "AddListener, event = None !!");

            if (_listeners.ContainsKey(eventID))
            {
                _listeners[eventID] -= callback;
            }
            else
            {
                Debug.Log("RemoveListener, not found key : " + eventID);
            }
        }

        /// <summary>
        /// Clears all the listener.
        /// </summary>
        public void ClearAllListener()
        {
            _listeners.Clear();
        }
        #endregion
    }


    #region Extension class
    /// <summary>
    /// Delare some "shortcut" for using EventDispatcher easier
    /// </summary>
    public static class EventDispatcherExtension
    {
        /// Use for registering with EventsManager
        public static void RegisterListener(this MonoBehaviour listener, EventID eventID, Action<object> callback)
        {
            EventDispatcher.Instance.RegisterListener(eventID, callback);
        }

        /// Post event with param
        public static void PostEvent(this MonoBehaviour listener, EventID eventID, object param)
        {
            EventDispatcher.Instance.PostEvent(eventID, param);
        }

        /// Post event with no param (param = null)
        public static void PostEvent(this MonoBehaviour sender, EventID eventID)
        {
            EventDispatcher.Instance.PostEvent(eventID, null);
        }

        public static void RemoveListener(this MonoBehaviour listener, EventID eventID, Action<object> callback)
        {
            EventDispatcher.Instance.RemoveListener(eventID, callback);
        }
    }
    #endregion
}