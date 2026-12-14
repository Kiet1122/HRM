declare const opaqueReferenceBrand: unique symbol;

type OpaqueString<TName extends string> = string & {
  readonly [opaqueReferenceBrand]: TName;
};

type OpaqueNumber<TName extends string> = number & {
  readonly [opaqueReferenceBrand]: TName;
};

export const ACTORS = Object.freeze([
  'Employee',
  'Manager',
  'HR',
  'Director',
  'Admin',
] as const);

export type Actor = (typeof ACTORS)[number];

export type FictionalIdentityId = OpaqueString<'FictionalIdentityId'>;
export type PermissionCatalogVersionId = OpaqueString<'PermissionCatalogVersionId'>;
export type PermissionProfileId = OpaqueString<'PermissionProfileId'>;
export type PermissionProfileVersionId = OpaqueString<'PermissionProfileVersionId'>;
export type OrganizationNodeId = OpaqueString<'OrganizationNodeId'>;
export type OrganizationScopeVersionId = OpaqueString<'OrganizationScopeVersionId'>;
export type DirectManagerAssignmentId = OpaqueString<'DirectManagerAssignmentId'>;
export type AccessContextId = OpaqueString<'AccessContextId'>;
export type AccessContextRevision = OpaqueNumber<'AccessContextRevision'>;
export type OwnedRecordReferenceId = OpaqueString<'OwnedRecordReferenceId'>;
export type RecordStateReferenceId = OpaqueString<'RecordStateReferenceId'>;

export interface PermissionProfileReference {
  readonly permissionCatalogVersionId: PermissionCatalogVersionId;
  readonly permissionProfileId: PermissionProfileId;
  readonly permissionProfileVersionId: PermissionProfileVersionId;
}

export interface OrganizationScopeReference {
  readonly organizationNodeId: OrganizationNodeId;
  readonly organizationScopeVersionId: OrganizationScopeVersionId;
}

export interface DirectManagerRelationshipReference {
  readonly directManagerAssignmentId: DirectManagerAssignmentId;
}

export interface AccessContextReference {
  readonly accessContextId: AccessContextId;
  readonly accessContextRevision: AccessContextRevision;
  readonly actor: Actor;
  readonly fictionalIdentityId: FictionalIdentityId;
  readonly permissionProfile: PermissionProfileReference;
  readonly organizationScope: OrganizationScopeReference;
  readonly directManagerRelationship?: DirectManagerRelationshipReference;
}
