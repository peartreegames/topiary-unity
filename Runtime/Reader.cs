using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using AOT;
using UnityEngine;
using UnityEngine.Scripting;

namespace PeartreeGames.Topiary.Unity
{
    public sealed class Reader : IDisposable
    {
        private static readonly Dictionary<IntPtr, Reader> Readers = new();
        private static Delegates.OnLineDelegate _onLineCallback;
        private static Delegates.OnChoicesDelegate _onChoicesCallback;
        private static IntPtr _linePtr;
        private static IntPtr _choicesPtr;

        private readonly ByteData _data;
        private readonly List<Line> _lines = new();
        private GCHandle _pinnedHandle;
        private IntPtr _vmPtr;
        private string _locale;
        private bool _forked;
        private string _bough;

        public Reader(ByteData data, Library.Severity logs = Library.Severity.Error)
        {
            Dialogue.EnsureInit();
            if (_onLineCallback == null)
            {
                _onLineCallback = OnLineCallback;
                _onChoicesCallback = OnChoicesCallback;
                _linePtr = Marshal.GetFunctionPointerForDelegate(_onLineCallback);
                _choicesPtr = Marshal.GetFunctionPointerForDelegate(_onChoicesCallback);
            }

            _data = data;
            _pinnedHandle = GCHandle.Alloc(data.bytes, GCHandleType.Pinned);
            _vmPtr = Library.createVm(_pinnedHandle.AddrOfPinnedObject(), (UIntPtr)data.bytes.Length, _linePtr,
                _choicesPtr, Dialogue.SubscriberPtr, Dialogue.LogPtr, logs);
            if (_vmPtr == IntPtr.Zero)
            {
                Dialogue.Log($"Reader failed to create a VM for {data.name}", Library.Severity.Error);
                _pinnedHandle.Free();
                return;
            }

            Readers.Add(_vmPtr, this);
            Dialogue.LoadFunctions(_vmPtr, data);
        }

        public bool Has(string bough) => _vmPtr != IntPtr.Zero && _data.Boughs.Contains(bough);

        // Runs the bough to its end in one call, passing every line; a fork ends the read there.
        public Line[] Read(string bough)
        {
            if (!Has(bough)) return Array.Empty<Line>();
            if (_locale != Dialogue.Locale)
            {
                Dialogue.ApplyLocale(_vmPtr, _data);
                _locale = Dialogue.Locale;
            }

            _lines.Clear();
            _forked = false;
            _bough = bough;
            Library.start(_vmPtr, bough);
            // A run returns paused on a line or fork, or stopped at the end or on an error.
            while (Library.canContinue(_vmPtr))
            {
                Library.run(_vmPtr);
                if (_forked || !Library.isWaiting(_vmPtr)) break;
                Library.continueRun(_vmPtr);
            }

            return _lines.ToArray();
        }

        public void Dispose()
        {
            if (_vmPtr != IntPtr.Zero)
            {
                Readers.Remove(_vmPtr);
                Library.destroyVm(_vmPtr);
                _vmPtr = IntPtr.Zero;
            }

            if (_pinnedHandle.IsAllocated) _pinnedHandle.Free();
        }

        [MonoPInvokeCallback(typeof(Delegates.OnLineDelegate)), Preserve]
        private static void OnLineCallback(IntPtr vmPtr, IntPtr linePtr)
        {
            try
            {
                if (Readers.TryGetValue(vmPtr, out var reader))
                    reader._lines.Add(Marshal.PtrToStructure<LineNative>(linePtr).ToManaged());
            }
            catch (Exception e) { Debug.LogException(e); }
        }

        [MonoPInvokeCallback(typeof(Delegates.OnChoicesDelegate)), Preserve]
        private static void OnChoicesCallback(IntPtr vmPtr, IntPtr choicesPtr, byte count)
        {
            if (!Readers.TryGetValue(vmPtr, out var reader)) return;
            reader._forked = true;
            Dialogue.Log($"{reader._data.name} {reader._bough} has a fork; read stopped there", Library.Severity.Warn);
        }
    }
}
