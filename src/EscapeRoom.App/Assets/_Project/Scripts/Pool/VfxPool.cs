using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EscapeRoom.App.Pool
{
    /// <summary>
    /// Object Pool tái sử dụng ParticleSystem (Cartoon FX) khi mở cửa hoặc tương tác ATM.
    /// Tránh phát sinh rác bộ nhớ GC do Instantiate/Destroy liên tục trong lúc chơi.
    /// </summary>
    public class VfxPool : MonoBehaviour
    {
        [SerializeField] private ParticleSystem _vfxPrefab;
        [SerializeField] private int _initialPoolSize = 5;
        [SerializeField] private float _defaultReturnDelay = 2.5f;

        private readonly Queue<ParticleSystem> _availableInstances = new Queue<ParticleSystem>();
        private Transform _poolRoot;

        public int AvailableCount => _availableInstances.Count;

        private void Awake()
        {
            GameObject rootObj = new GameObject("VfxPool_Container");
            rootObj.transform.SetParent(transform, false);
            _poolRoot = rootObj.transform;

            PrewarmPool();
        }

        /// <summary>
        /// Lấy một hiệu ứng hạt từ Pool, phát tại vị trí chỉ định và tự thu hồi sau khi chạy xong.
        /// </summary>
        public void SpawnAt(Vector3 worldPosition)
        {
            if (_vfxPrefab == null)
            {
                return;
            }

            ParticleSystem instance = null;
            while (_availableInstances.Count > 0 && instance == null)
            {
                instance = _availableInstances.Dequeue();
            }

            if (instance == null)
            {
                instance = CreateNewInstance();
            }

            instance.transform.position = worldPosition;
            instance.gameObject.SetActive(true);
            instance.Clear(true);
            instance.Play(true);

            float duration = CalculateReturnDelay(instance);
            StartCoroutine(ReturnAfterDelay(instance, duration));
        }

        private void PrewarmPool()
        {
            if (_vfxPrefab == null || _initialPoolSize <= 0)
            {
                return;
            }

            for (int i = 0; i < _initialPoolSize; i++)
            {
                ParticleSystem instance = CreateNewInstance();
                _availableInstances.Enqueue(instance);
            }
        }

        private ParticleSystem CreateNewInstance()
        {
            ParticleSystem instance = Instantiate(_vfxPrefab, _poolRoot);
            ParticleSystem.MainModule main = instance.main;
            main.playOnAwake = false;
            main.stopAction = ParticleSystemStopAction.None;

            instance.gameObject.SetActive(false);
            return instance;
        }

        private float CalculateReturnDelay(ParticleSystem instance)
        {
            ParticleSystem.MainModule main = instance.main;
            float computed = main.duration + main.startLifetime.constantMax;
            return computed > 0.1f ? computed : _defaultReturnDelay;
        }

        private IEnumerator ReturnAfterDelay(ParticleSystem instance, float delaySeconds)
        {
            yield return new WaitForSeconds(delaySeconds);

            if (instance == null)
            {
                yield break;
            }

            instance.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            instance.gameObject.SetActive(false);
            _availableInstances.Enqueue(instance);
        }
    }
}