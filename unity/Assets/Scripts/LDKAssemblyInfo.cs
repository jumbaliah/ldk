using System.Runtime.CompilerServices;

// The EditMode tests use the save-storage seam in LDKPersistence (internal).
[assembly: InternalsVisibleTo("LDK.Tests.EditMode")]
