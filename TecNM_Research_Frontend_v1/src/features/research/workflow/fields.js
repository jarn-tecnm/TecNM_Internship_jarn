// Campos de captura de este módulo y sus referencias a la API.
export const fields = {
  CallCreate: [
    ["code", "Código", "text", { maxLength: 80, required: true }],
    ["name", "Nombre", "text", { maxLength: 250, required: true }],
    ["description", "Descripción", "textarea", { nullable: true }],
    ["organizationId", "Organización", "select", { source: "organizations", required: true, numeric: true }],
    ["callTypeId", "Tipo de convocatoria", "select", { source: "call-types", required: true, numeric: true }],
    ["opensAt", "Apertura", "datetime-local", { required: true }],
    ["closesAt", "Cierre", "datetime-local", { required: true }],
    ["displayOrder", "Orden", "number", { min: 0, max: 2147483647, defaultValue: 0, numeric: true }],
    ["notes", "Notas", "textarea", { nullable: true }],
  ],
  CallDocumentRequirementsCreate: [
    ["title", "Título", "text", { maxLength: 300, required: true }],
    ["documentTypeId", "Tipo documental", "select", { source: "document-types", required: true, numeric: true }],
    ["workflowStage", "Etapa", "select", { choices: {"application": "Postulación", "submission": "Envío", "academic_authorization": "Autorización académica", "progress": "Avance", "closure": "Cierre"}, maxLength: 40, required: true }],
    ["isRequired", "Obligatorio", "checkbox"],
    ["displayOrder", "Orden", "number", { min: 0, max: 2147483647, defaultValue: 0, numeric: true }],
    ["notes", "Notas", "textarea", { nullable: true }],
  ],
  CallRequirementsCreate: [
    ["title", "Título", "text", { maxLength: 300, required: true }],
    ["description", "Descripción", "textarea", { required: true }],
    ["isRequired", "Obligatorio", "checkbox"],
    ["displayOrder", "Orden", "number", { min: 0, max: 2147483647, defaultValue: 0, numeric: true }],
    ["notes", "Notas", "textarea", { nullable: true }],
  ],
  Application: [
    ["callId", "Convocatoria", "select", { source: "calls", required: true, numeric: true }],
    ["applicationNumber", "Número de postulación", "text", { nullable: true, maxLength: 120 }],
    ["requestedAmount", "Importe solicitado", "number", { min: 0, max: 9999999999999.99, step: "any", required: true, numeric: true }],
    ["displayOrder", "Orden", "number", { min: 0, max: 2147483647, defaultValue: 0, numeric: true }],
    ["notes", "Notas", "textarea", { nullable: true }],
  ],
  Submission: [
    ["committeeId", "Comité", "select", { source: "committees", required: true, numeric: true }],
    ["applicationId", "Postulación", "select", { source: "@applications", nullable: true, numeric: true }],
  ],
  ProcessingStatus: [
    ["processingStatus", "Estado de tramitación", "select", { choices: {"completed": "Completado", "withdrawn": "Retirado"}, required: true }],
  ],
  Committees: [
    ["name", "Nombre", "text", { maxLength: 300, required: true }],
    ["academicProgramId", "Programa académico", "select", { source: "academic-programs", nullable: true, numeric: true }],
    ["startsOn", "Fecha de inicio", "date", { required: true }],
    ["endsOn", "Fecha de término", "date", { nullable: true }],
    ["displayOrder", "Orden", "number", { min: 0, max: 2147483647, defaultValue: 0, numeric: true }],
    ["notes", "Notas", "textarea", { nullable: true }],
  ],
  CommitteesMembers: [
    ["userId", "Usuario", "select", { source: "users", required: true, numeric: true }],
    ["committeeRoleId", "Rol en el comité", "select", { source: "committee-roles", required: true, numeric: true }],
    ["startsOn", "Fecha de inicio", "date", { required: true }],
    ["endsOn", "Fecha de término", "date", { nullable: true }],
    ["displayOrder", "Orden", "number", { min: 0, max: 2147483647, defaultValue: 0, numeric: true }],
    ["notes", "Notas", "textarea", { nullable: true }],
  ],
  ReviewAssignment: [
    ["committeeMemberId", "Integrante del comité", "select", { source: "@committee-members", required: true, numeric: true }],
  ],
  ReviewDraft: [
    ["assessment", "Valoración", "textarea", { nullable: true }],
  ],
  ReviewStatus: [
    ["statusId", "Estado", "select", { source: "review-statuses", required: true, numeric: true }],
  ],
  CompleteReview: [
    ["outcomeId", "Resultado", "select", { source: "review-outcomes", required: true, numeric: true }],
    ["assessment", "Valoración", "textarea", { required: true }],
  ],
  Decision: [
    ["statusId", "Estado", "select", { source: "academic-authorization-statuses", required: true, numeric: true }],
    ["rationale", "Fundamento", "textarea", { required: true }],
    ["documentId", "Oficio de resolución", "select", { source: "@decision-document", required: true, numeric: true }],
  ],
}
