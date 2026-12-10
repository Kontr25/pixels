using System;
using UnityEngine.Scripting.APIUpdating;
using Vortex.Tools.TimeSystem;
using Vortex.Tools.EditorSupport.Attributes;

namespace Vortex.Tools.UI.StateSwitcher
{
    /// <summary>
    /// Класс элемента состояния.
    /// Можно при наследовании расширять функционал для добавления управляемых элементов
    /// </summary>
    [Serializable]
    [ClassLabel("$DropDownItemName")]
    [MovedFrom(false, "UI.StateSwitcher", "ui", "StateItem")]
    public abstract class StateItem : IDisposable
    {
        public abstract void Set();

        public abstract void DefaultState();

        public virtual void Dispose()
        {
            TimeController.RemoveCall(this);
        }

#if UNITY_EDITOR
        public abstract string DropDownItemName { get; }
        public abstract string DropDownGroupName { get; }
        public abstract StateItem Clone();
#endif
    }
}