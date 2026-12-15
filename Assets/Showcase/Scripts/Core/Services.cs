using System;
using System.Collections.Generic;

namespace Lanternfall
{
    /// <summary>
    /// A small service locator for systems that live for the whole session, such as the save system and audio.
    /// </summary>
    /// <remarks>
    /// Register services from a bootstrap scene before gameplay scenes load. Gameplay code should prefer
    /// serialized references and use <see cref="Services"/> only for true singletons.
    /// </remarks>
    public static class Services
    {
        static readonly Dictionary<Type, object> s_Services = new Dictionary<Type, object>();

        /// <summary>Registers <paramref name="service"/> as the instance of <typeparamref name="T"/>.</summary>
        /// <typeparam name="T">The type other code asks for, usually an interface.</typeparam>
        /// <param name="service">The instance.</param>
        /// <exception cref="ArgumentNullException"><paramref name="service"/> is <c>null</c>.</exception>
        public static void Register<T>(T service) where T : class
        {
            s_Services[typeof(T)] = service ?? throw new ArgumentNullException(nameof(service));
        }

        /// <summary>Returns the registered instance of <typeparamref name="T"/>.</summary>
        /// <typeparam name="T">The service type.</typeparam>
        /// <returns>The instance.</returns>
        /// <exception cref="InvalidOperationException">No instance is registered. Call <see cref="Register{T}(T)"/> first.</exception>
        public static T Get<T>() where T : class
        {
            if (TryGet(out T service))
            {
                return service;
            }
            throw new InvalidOperationException($"No {typeof(T).Name} is registered. Register it from the bootstrap scene.");
        }

        /// <summary>Gets the registered instance of <typeparamref name="T"/>, if there is one.</summary>
        /// <typeparam name="T">The service type.</typeparam>
        /// <param name="service">The instance, or <c>null</c>.</param>
        /// <returns>Whether an instance is registered.</returns>
        public static bool TryGet<T>(out T service) where T : class
        {
            s_Services.TryGetValue(typeof(T), out var found);
            service = found as T;
            return service != null;
        }

        /// <summary>Removes every registered service. Called when returning to the main menu.</summary>
        public static void Clear() => s_Services.Clear();
    }
}
