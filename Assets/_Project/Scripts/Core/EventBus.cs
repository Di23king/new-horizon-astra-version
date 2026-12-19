using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace NewHorizon.Core
{
    /// <summary>
    /// Типизированная шина событий для кросс-модульного взаимодействия.
    /// Модули не ссылаются друг на друга напрямую — они публикуют/подписываются на события.
    /// Потокобезопасно в рамках главного потока Unity; вызывать только из main thread.
    /// </summary>
    // NoAutoStaticsCleanup: сброс статики выполняется вручную в ResetStatics()
    // через [RuntimeInitializeOnLoadMethod(SubsystemRegistration)] — он гарантированно
    // срабатывает при входе в Play Mode и при выключенном Domain Reload.
    // Auto на readonly-коллекциях с инициализаторами не применяется намеренно
    // (риск UAL0011/UAC0034 у генератора) — ручной сброс эквивалентен и уже протестирован логикой.
    [NoAutoStaticsCleanup]
    public static class EventBus
    {
        static readonly Dictionary<Type, List<Delegate>> _handlers = new Dictionary<Type, List<Delegate>>(16);
        static readonly Stack<List<Delegate>> _bufferPool = new Stack<List<Delegate>>(4);

        /// <summary>
        /// Сброс статического состояния при старте Play Mode
        /// (нужен при выключенном Domain Reload в Fast Enter Play Mode).
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _handlers.Clear();
            _bufferPool.Clear();
        }

        public static void Subscribe<T>(Action<T> handler)
        {
            if (handler == null) return;
            var type = typeof(T);
            if (!_handlers.TryGetValue(type, out var list))
            {
                list = new List<Delegate>(8);
                _handlers[type] = list;
            }
            if (!list.Contains(handler)) list.Add(handler);
        }

        public static void Unsubscribe<T>(Action<T> handler)
        {
            if (handler == null) return;
            if (_handlers.TryGetValue(typeof(T), out var list))
            {
                list.Remove(handler);
                if (list.Count == 0) _handlers.Remove(typeof(T));
            }
        }

        /// <summary>
        /// Рассылка события. Приёмники копируются во временный буфер,
        /// поэтому подписка/отписка внутри обработчика безопасна.
        /// </summary>
        public static void Raise<T>(T evt)
        {
            if (!_handlers.TryGetValue(typeof(T), out var list) || list.Count == 0) return;

            var buffer = _bufferPool.Count > 0 ? _bufferPool.Pop() : new List<Delegate>(8);
            try
            {
                buffer.AddRange(list);
                for (int i = 0; i < buffer.Count; i++)
                {
                    if (buffer[i] is Action<T> action) action(evt);
                }
            }
            finally
            {
                buffer.Clear();
                _bufferPool.Push(buffer);
            }
        }

        /// <summary>Полная очистка (вызывается при смене игрового контекста, например при загрузке сейва).</summary>
        public static void Clear() => _handlers.Clear();
    }
}
