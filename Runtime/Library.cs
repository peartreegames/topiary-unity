using System;
using System.Runtime.InteropServices;

namespace PeartreeGames.Topiary.Unity
{
    public static class Library
    {
        public enum Severity : byte
        {
            Debug,
            Info,
            Warn,
            Error
        }

        [DllImport("topi", CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr createVm(
            IntPtr bytesPtr,
            UIntPtr bytesLength,
            IntPtr onLinePtr,
            IntPtr onChoicesPtr,
            IntPtr onValueChangedPtr,
            IntPtr logPtr,
            Severity severity
        );

        [DllImport("topi", CallingConvention = CallingConvention.Cdecl)]
        public static extern void destroyVm(IntPtr vmPtr);

        [DllImport("topi", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        public static extern bool setLocale(IntPtr vmPtr, IntPtr dataPtr, UIntPtr dataLen);

        [DllImport("topi", CallingConvention = CallingConvention.Cdecl)]
        public static extern void removeLocale(IntPtr vmPtr);

        [DllImport("topi", CallingConvention = CallingConvention.Cdecl)]
        public static extern void start(IntPtr vmPtr,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string bough);

        [DllImport("topi", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U4)]
        public static extern UIntPtr compile(
            [MarshalAs(UnmanagedType.LPUTF8Str)] string path,
            [Out] byte[] output,
            UIntPtr capacity,
            IntPtr logPtr,
            Severity severity
        );

        [DllImport("topi", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U4)]
        public static extern UIntPtr calculateCompileSize(
            [MarshalAs(UnmanagedType.LPUTF8Str)] string path,
            IntPtr logPtr,
            Severity severity
        );

        [DllImport("topi", CallingConvention = CallingConvention.Cdecl)]
        public static extern void run(IntPtr vmPtr);

        [DllImport("topi", CallingConvention = CallingConvention.Cdecl)]
        public static extern void selectContinue(IntPtr vmPtr);

        [DllImport("topi", CallingConvention = CallingConvention.Cdecl)]
        public static extern void continueRun(IntPtr vmPtr);

        [DllImport("topi", CallingConvention = CallingConvention.Cdecl)]
        public static extern void suspendVm(IntPtr vmPtr);

        [DllImport("topi", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        public static extern bool isInJump(IntPtr vmPtr);

        [DllImport("topi", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        public static extern bool canContinue(IntPtr vmPtr);

        [DllImport("topi", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        public static extern bool isWaiting(IntPtr vmPtr);

        [DllImport("topi", CallingConvention = CallingConvention.Cdecl)]
        public static extern void selectChoice(IntPtr vmPtr, UIntPtr index);

        [DllImport("topi", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        public static extern bool subscribe(IntPtr vmPtr,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string name);

        [DllImport("topi", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        public static extern bool unsubscribe(IntPtr vmPtr,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string name);

        [DllImport("topi", CallingConvention = CallingConvention.Cdecl)]
        public static extern void setExternFunc(
            IntPtr vmPtr,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string name,
            IntPtr funcPtr,
            byte arity,
            IntPtr userData,
            IntPtr freePtr);

        [DllImport("topi", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U4)]
        public static extern UIntPtr calculateStateSize(IntPtr vmPtr);

        [DllImport("topi", CallingConvention = CallingConvention.Cdecl)]
        public static extern UIntPtr saveState(IntPtr vmPtr, [Out] byte[] output, UIntPtr capacity);

        [DllImport("topi", CallingConvention = CallingConvention.Cdecl)]
        public static extern void loadState(IntPtr vmPtr,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string json, UIntPtr jsonLength);

        [DllImport("topi", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        public static extern bool saveStateFile(IntPtr vmPtr,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string path);

        [DllImport("topi", CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        public static extern bool loadStateFile(IntPtr vmPtr,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string path);

        [DllImport("topi", CallingConvention = CallingConvention.Cdecl)]
        public static extern void setPanicHandler(IntPtr handlerPtr);
    }
}