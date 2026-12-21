using System;
using System.Collections.Generic;
using UnityEngine;

namespace NordicPlatformer.ARGame
{
    public sealed class ARObjectPool<T> where T : Component
    {
        private readonly Func<T> factory;
        private readonly Queue<T> idle = new Queue<T>(16);

        public ARObjectPool(Func<T> createFunc, int prewarmCount = 0)
        {
            factory = createFunc;
            for (int i = 0; i < prewarmCount; i++)
            {
                var inst = factory();
                inst.gameObject.SetActive(false);
                idle.Enqueue(inst);
            }
        }

        public T Rent()
        {
            while (idle.Count > 0)
            {
                var item = idle.Dequeue();
                if (item != null) return item;
            }
            return factory();
        }

        public void Release(T item)
        {
            if (item == null) return;
            item.gameObject.SetActive(false);
            idle.Enqueue(item);
        }
    }
}
