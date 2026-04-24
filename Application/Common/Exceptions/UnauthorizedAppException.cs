using System.Diagnostics;

namespace Application.Common.Exceptions;

[DebuggerNonUserCode]
public sealed class UnauthorizedAppException(string message) : AppException(message);

