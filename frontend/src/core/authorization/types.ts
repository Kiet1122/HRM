import type {
  AccessContextReference,
  OrganizationNodeId,
  OwnedRecordReferenceId,
  RecordStateReferenceId,
} from '../access-context/types';
import type { CanonicalPermissionId } from '../permissions/catalog';

export const DISCLOSURE_CLASSIFICATIONS = Object.freeze([
  'EXPLICIT_PERMISSION_DENIED',
  'NONDISCLOSING_UNAVAILABLE',
] as const);

export type DisclosureClassification = (typeof DISCLOSURE_CLASSIFICATIONS)[number];

export const DATA_SENSITIVITY_CLASSES = Object.freeze([
  'TECHNICAL',
  'ORDINARY_BUSINESS',
  'RESTRICTED_PERSONAL',
  'PAYROLL_SENSITIVE',
] as const);

export type DataSensitivityClass = (typeof DATA_SENSITIVITY_CLASSES)[number];

export interface AuthorizationSubject {
  readonly accessContext: AccessContextReference;
}

export interface AuthorizationTarget {
  readonly organizationNodeId?: OrganizationNodeId;
  readonly ownedRecordReferenceId?: OwnedRecordReferenceId;
  readonly recordStateReferenceId?: RecordStateReferenceId;
  readonly sensitivity: DataSensitivityClass;
}

export interface AuthorizationInput {
  readonly subject: AuthorizationSubject;
  readonly requestedPermission: CanonicalPermissionId;
  readonly target: AuthorizationTarget;
  readonly disclosureClassification: DisclosureClassification;
}

export const AUTHORIZATION_DENIAL_REASONS = Object.freeze([
  'INVALID_IDENTITY',
  'ACTOR_INCOMPATIBLE',
  'PERMISSION_REJECTED',
  'OUT_OF_SCOPE',
  'OWNERSHIP_REQUIRED',
  'DIRECT_MANAGER_RELATIONSHIP_REQUIRED',
  'SENSITIVITY_RESTRICTED',
  'INVALID_RECORD_STATE',
  'BUSINESS_PRECONDITION_FAILED',
] as const);

export type AuthorizationDenialReason = (typeof AUTHORIZATION_DENIAL_REASONS)[number];

export type AuthorizationResult =
  | {
      readonly allowed: true;
      readonly decision: 'ALLOW';
      readonly evaluatedContextRevision: AccessContextReference['accessContextRevision'];
    }
  | {
      readonly allowed: false;
      readonly decision: 'DENY';
      readonly denialReason: AuthorizationDenialReason;
      readonly disclosureClassification: DisclosureClassification;
      readonly evaluatedContextRevision: AccessContextReference['accessContextRevision'];
    };
