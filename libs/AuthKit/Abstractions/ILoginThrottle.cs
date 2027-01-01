// Contract of the protection against password guessing.
using System;

namespace AuthKit.Abstractions
{

    public interface ILoginThrottle
    {

        // True while the key is locked.
        bool IsLocked(string Key);

        // Records a failed attempt (may lock the key).
        void SetFailure(string Key);

        // Records a success: the failure counter of the key restarts from zero.
        void SetSuccess(string Key);

    }

}
