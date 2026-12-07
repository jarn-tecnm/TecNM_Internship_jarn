using TecNM.Research.Common;

namespace TecNM.Research.Entities;

public interface ICatalogRecord : IAuditedRecord
{
    string Code { get; set; }
    string Name { get; set; }
}

public partial class COrganizationTypes : ICatalogRecord { }
public partial class COrganizations : ICatalogRecord { }
public partial class CAcademicPrograms : ICatalogRecord { }
public partial class CAcademicFields : ICatalogRecord { }
public partial class CResearchLines : ICatalogRecord { }
public partial class CDegreeLevels : ICatalogRecord { }
public partial class CAcademicGroupLevels : ICatalogRecord { }
public partial class CCallTypes : ICatalogRecord { }
public partial class CDocumentTypes : ICatalogRecord { }
public partial class CCurrencies : ICatalogRecord { }
public partial class CBudgetCategories : ICatalogRecord { }
public partial class CFundingSources : ICatalogRecord { }
public partial class CResearchersRoles : ICatalogRecord { }
public partial class CProjectStatuses : ICatalogRecord { }
public partial class CObjectiveStatuses : ICatalogRecord { }
public partial class CMilestoneStatuses : ICatalogRecord { }
public partial class CActivityStatuses : ICatalogRecord { }
public partial class CResearchOutputsTypes : ICatalogRecord { }
public partial class CCommitteeRoles : ICatalogRecord { }
public partial class CReviewOutcomes : ICatalogRecord { }
public partial class CReviewStatuses : ICatalogRecord { }
public partial class CAcademicAuthorizationStatuses : ICatalogRecord { }
public partial class CRoles : ICatalogRecord { }
public partial class CPermissions : ICatalogRecord { }
