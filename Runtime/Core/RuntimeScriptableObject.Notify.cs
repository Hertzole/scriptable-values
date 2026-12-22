#nullable enable
#if SCRIPTABLE_VALUES_RUNTIME_BINDING && SCRIPTABLE_VALUES_UITOOLKIT
#define SCRIPTABLE_VALUES_DO_UI_TOOLKIT
#endif // SCRIPTABLE_VALUES_RUNTIME_BINDING

using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Hertzole.ScriptableValues.Helpers;
using UnityEngine.Assertions;
#if SCRIPTABLE_VALUES_DO_UI_TOOLKIT
using System;
using Unity.Properties;
using UnityEngine.UIElements;
#endif // SCRIPTABLE_VALUES_RUNTIME_BINDING

namespace Hertzole.ScriptableValues
{
    partial class RuntimeScriptableObject :
#if SCRIPTABLE_VALUES_DO_UI_TOOLKIT
        IDataSourceViewHashProvider,
        INotifyBindablePropertyChanged,
#endif // SCRIPTABLE_VALUES_RUNTIME_BINDING
        INotifyPropertyChanging,
        INotifyPropertyChanged
    {
        private event PropertyChangingEventHandler? OnNotifyPropertyChanging;
        private event PropertyChangedEventHandler? OnNotifyPropertyChanged;

        event PropertyChangingEventHandler? INotifyPropertyChanging.PropertyChanging
        {
            add { OnNotifyPropertyChanging += value; }
            remove { OnNotifyPropertyChanging -= value; }
        }
        event PropertyChangedEventHandler? INotifyPropertyChanged.PropertyChanged
        {
            add { OnNotifyPropertyChanged += value; }
            remove { OnNotifyPropertyChanged -= value; }
        }

        /// <summary>
        ///     Invoke the <see cref="INotifyPropertyChanging.PropertyChanging" /> event with the given property name.
        /// </summary>
        /// <param name="propertyName">The name of the property that is changing.</param>
        protected void NotifyPropertyChanging([CallerMemberName] string propertyName = "")
        {
            // Check first if the event is null to avoid creating a new PropertyChangingEventArgs
            if (OnNotifyPropertyChanging != null)
            {
                NotifyPropertyChanging(new PropertyChangingEventArgs(propertyName));
            }
        }

        /// <summary>
        ///     Invokes the <see cref="INotifyPropertyChanging.PropertyChanging" /> event with the given
        ///     <see cref="PropertyChangingEventArgs" />.
        /// </summary>
        /// <param name="args">The <see cref="PropertyChangingEventArgs" /> to use.</param>
        protected void NotifyPropertyChanging(PropertyChangingEventArgs args)
        {
            Assert.IsNotNull(args);

            OnNotifyPropertyChanging?.Invoke(this, args);
        }

        /// <summary>
        ///     Invoke the <see cref="INotifyPropertyChanged.PropertyChanged" /> event and the
        ///     <see cref="INotifyBindablePropertyChanged.propertyChanged" /> event with the given property name.
        /// </summary>
        /// <param name="propertyName">The name of the property that has changed.</param>
        protected void NotifyPropertyChanged([CallerMemberName] string propertyName = "")
        {
            // Check first if the event is null to avoid creating a new PropertyChangedEventArgs
            if (OnNotifyPropertyChanged != null)
            {
                NotifyPropertyChanged(new PropertyChangedEventArgs(propertyName));
            }
            else
            {
                // If the event is null, we can still notify Unity about the property change.
                // NotifyPropertyChanged would call this otherwise...
                NotifyUnityPropertyChanged(propertyName);
            }
        }

        /// <summary>
        ///     Invoke the <see cref="INotifyPropertyChanged.PropertyChanged" /> event and the
        ///     <see cref="INotifyBindablePropertyChanged.propertyChanged" /> event with the given
        ///     <see cref="PropertyChangedEventArgs" />.
        /// </summary>
        /// <param name="args">The <see cref="PropertyChangedEventArgs" /> to use.</param>
        protected void NotifyPropertyChanged(PropertyChangedEventArgs args)
        {
            Assert.IsNotNull(args);
            Assert.IsNotNull(args.PropertyName);

            NotifyUnityPropertyChanged(args.PropertyName!);
            OnNotifyPropertyChanged?.Invoke(this, args);
        }

        [Conditional("SCRIPTABLE_VALUES_DO_UI_TOOLKIT")]
        private void NotifyUnityPropertyChanged(string propertyName)
        {
#if SCRIPTABLE_VALUES_DO_UI_TOOLKIT
            OnPropertyChanged?.Invoke(this, new BindablePropertyChangedEventArgs(new BindingId(new PropertyPath(propertyName))));
#endif // SCRIPTABLE_VALUES_DO_UI_TOOLKIT
        }

        /// <summary>
        ///     Sets a field to a new value and notifies the property changed event.
        /// </summary>
        /// <remarks>Calling this will not notify any property changes if the new value is the same as the current field value.</remarks>
        /// <param name="field">The field to set.</param>
        /// <param name="newValue">The new value to set.</param>
        /// <param name="propertyName">The name of the property that is changing.</param>
        /// <typeparam name="T">The type of the field.</typeparam>
        /// <returns><c>true</c> if the field was changed; otherwise, <c>false</c>.</returns>
        protected bool SetField<T>(ref T field, T newValue, [CallerMemberName] string propertyName = "")
        {
            if (EqualityHelper.Equals(field, newValue))
            {
                return false;
            }

            PropertyChangingEventArgs? changingEventArgs = null;
            PropertyChangedEventArgs? changedEventArgs = null;

            // Only create the event args if the event is not null
            if (OnNotifyPropertyChanging != null)
            {
                changingEventArgs = new PropertyChangingEventArgs(propertyName);
            }

            if (OnNotifyPropertyChanged != null)
            {
                changedEventArgs = new PropertyChangedEventArgs(propertyName);
            }

            return SetFieldInternal(ref field, newValue, changingEventArgs, changedEventArgs, propertyName);
        }

        /// <summary>
        ///     Sets a field to a new value and notifies the property changed event.
        /// </summary>
        /// <param name="field">The field to set.</param>
        /// <param name="newValue">The new value to set.</param>
        /// <param name="changingArgs">The <see cref="PropertyChangingEventArgs" /> to use.</param>
        /// <param name="changedArgs">The <see cref="PropertyChangedEventArgs" /> to use.</param>
        /// <typeparam name="T">The type of the field.</typeparam>
        /// <returns><c>true</c> if the field was changed; otherwise, <c>false</c>.</returns>
        protected bool SetField<T>(ref T field, T newValue, PropertyChangingEventArgs changingArgs, PropertyChangedEventArgs changedArgs)
        {
            if (EqualityHelper.Equals(field, newValue))
            {
                return false;
            }

            return SetFieldInternal(ref field, newValue, changingArgs, changedArgs, changedArgs.PropertyName!);
        }

        private bool SetFieldInternal<T>(ref T field,
            T newValue,
            PropertyChangingEventArgs? changingArgs,
            PropertyChangedEventArgs? changedArgs,
            string propertyName)
        {
            Assert.IsNotNull(changingArgs);
            Assert.IsNotNull(changedArgs);
            Assert.IsNotNull(propertyName);

            if (changingArgs != null)
            {
                NotifyPropertyChanging(changingArgs);
            }

            field = newValue;

            if (changedArgs != null)
            {
                NotifyPropertyChanged(changedArgs);
            }
            else
            {
                NotifyUnityPropertyChanged(propertyName);
            }

            return true;
        }

        /// <summary>
        ///     Warns if there are any left-over subscribers to the events.
        /// </summary>
        /// <remarks>This will only be called in the Unity editor and builds with the DEBUG flag.</remarks>
        [Conditional("DEBUG")]
        protected virtual void WarnIfLeftOverSubscribers()
        {
            EventHelper.WarnIfLeftOverSubscribers(OnNotifyPropertyChanging, "INotifyPropertyChanging.PropertyChanging", this);
            EventHelper.WarnIfLeftOverSubscribers(OnNotifyPropertyChanged, "INotifyPropertyChanged.PropertyChanged", this);
#if SCRIPTABLE_VALUES_DO_UI_TOOLKIT
            EventHelper.WarnIfLeftOverSubscribers(OnPropertyChanged, "INotifyBindablePropertyChanged.propertyChanged", this);
#endif // SCRIPTABLE_VALUES_DO_UI_TOOLKIT
        }

#if SCRIPTABLE_VALUES_DO_UI_TOOLKIT
        private event EventHandler<BindablePropertyChangedEventArgs>? OnPropertyChanged;

        event EventHandler<BindablePropertyChangedEventArgs> INotifyBindablePropertyChanged.propertyChanged
        {
            add { OnPropertyChanged += value; }
            remove { OnPropertyChanged -= value; }
        }

        /// <summary>
        ///     Computes a hash code for the view of the data source.
        /// </summary>
        /// <returns>A hash code for the current object.</returns>
        protected virtual long GetViewHashCode()
        {
            return GetHashCode();
        }

        long IDataSourceViewHashProvider.GetViewHashCode()
        {
            return GetViewHashCode();
        }
#endif // SCRIPTABLE_VALUES_DO_UI_TOOLKIT
    }
}