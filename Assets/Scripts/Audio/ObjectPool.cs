using System.Collections.Generic;
using UnityEngine;

namespace Enfity.UsefulUnitySystems
{
    public class ObjectPool<T> where T : Component
    {
        public int AvailableCount => pool.Count;

        private readonly T prefab;
        private readonly Transform parent;
        private readonly Queue<T> pool;
        private readonly int initialSize;

        public ObjectPool(T prefab, int initialSize = 8, Transform parent = null)
        {
            this.prefab = prefab;
            this.parent = parent;
            this.initialSize = initialSize;
            pool = new Queue<T>();

            Prepare();
        }

        public T Get(Vector3 position, Quaternion rotation)
        {
            if (pool.Count == 0)
            {
                T newObj = Object.Instantiate(prefab, parent);
                newObj.gameObject.SetActive(false);
                pool.Enqueue(newObj);
            }

            T obj = pool.Dequeue();
            obj.transform.position = position;
            obj.transform.rotation = rotation;
            obj.gameObject.SetActive(true);

            return obj;
        }

        public void Return(T obj)
        {
            if (obj != null)
            {
                obj.gameObject.SetActive(false);
                pool.Enqueue(obj);
            }
        }

        public void Clear()
        {
            while (pool.Count > 0)
            {
                T obj = pool.Dequeue();
                if (obj != null)
                    Object.Destroy(obj.gameObject);
            }
        }

        private void Prepare()
        {
            for (int i = 0; i < initialSize; i++)
            {
                T obj = Object.Instantiate(prefab, parent);
                obj.gameObject.SetActive(false);
                pool.Enqueue(obj);
            }
        }
    }
}