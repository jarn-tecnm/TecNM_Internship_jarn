using TecNM.Research.Common;

namespace TecNM.Research.Entities;

public partial class Documents : IAuditedRecord { }

public partial class CCallTypes : IAuditedRecord { }

public partial class CallsDocumentRequirements : IAuditedRecord { }

public partial class CDocumentTemplates : IAuditedRecord { }

public partial class CallsRequirements : IAuditedRecord { }

public partial class CDocumentTypes : IAuditedRecord { }

public partial class CCalls : IAuditedRecord { }

public partial class AcademicAuthorizationsHistory : IAuditedRecord { }

public partial class AcademicGroups : IAuditedRecord { }

public partial class AcademicGroupsResearchers : IAuditedRecord { }

public partial class AcademicGroupsStatusHistory : IAuditedRecord { }

public partial class Activities : IAuditedRecord { }

public partial class ActivitiesStatusHistory : IAuditedRecord { }

public partial class Committees : IAuditedRecord { }

public partial class CommitteesMembers : IAuditedRecord { }

public partial class Milestones : IAuditedRecord { }

public partial class MilestonesStatusHistory : IAuditedRecord { }

public partial class Objectives : IAuditedRecord { }

public partial class ObjectivesStatusHistory : IAuditedRecord { }

public partial class Projects : IAuditedRecord { }

public partial class ProjectsAcademicGroups : IAuditedRecord { }

public partial class ProjectsApplications : IAuditedRecord { }

public partial class ProjectsBudgetItems : IAuditedRecord { }

public partial class ProjectsExpenses : IAuditedRecord { }

public partial class ProjectsFunding : IAuditedRecord { }

public partial class ProjectsLeads : IAuditedRecord { }

public partial class ProjectsResearchLines : IAuditedRecord { }

public partial class ProjectsResearchers : IAuditedRecord { }

public partial class ProjectsReviews : IAuditedRecord { }

public partial class ProjectsStatusHistory : IAuditedRecord { }

public partial class ProjectsStudents : IAuditedRecord { }

public partial class ProjectsSubmissions : IAuditedRecord { }

public partial class ResearchOutputs : IAuditedRecord { }

public partial class ResearchOutputsResearchers : IAuditedRecord { }

public partial class Researchers : IAuditedRecord { }

public partial class ResearchersDegrees : IAuditedRecord { }

public partial class ResearchersExperiences : IAuditedRecord { }

public partial class ResearchersOrganizations : IAuditedRecord { }

public partial class ResearchersResearchLines : IAuditedRecord { }

public partial class Students : IAuditedRecord { }

public partial class Users : IAuditedRecord { }

public partial class UsersRoles : IAuditedRecord { }


public partial class ProjectsDocuments : TecNM.Research.Features.Documents.IVersionedDocument { }

public partial class ProjectsApplicationsDocuments : TecNM.Research.Features.Documents.IVersionedDocument { }

public partial class ProjectsBudgetDocuments : TecNM.Research.Features.Documents.IVersionedDocument { }

public partial class ProjectsFundingDocuments : TecNM.Research.Features.Documents.IVersionedDocument { }

public partial class ProjectsExpensesDocuments : TecNM.Research.Features.Documents.IVersionedDocument { }

public partial class ResearchOutputsDocuments : TecNM.Research.Features.Documents.IVersionedDocument { }

public partial class ObjectivesStatusHistoryDocuments : TecNM.Research.Features.Documents.IVersionedDocument { }

public partial class MilestonesStatusHistoryDocuments : TecNM.Research.Features.Documents.IVersionedDocument { }

public partial class ActivitiesStatusHistoryDocuments : TecNM.Research.Features.Documents.IVersionedDocument { }
