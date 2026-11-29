using System;

namespace Fin.Core.Enums
{
    [Flags]
    public enum UserRole
    {
        None = 0,
        Viewer = 1,
        Builder = 2,
        Validator = 4,
        Approver = 8,
        Admin = Viewer | Builder | Validator | Approver
    }
}
