import { describe, expect, expectTypeOf, it } from 'vitest';
import {
  ACTORS,
  type AccessContextId,
  type AccessContextReference,
  type AccessContextRevision,
  type Actor,
  type FictionalIdentityId,
  type OrganizationNodeId,
  type OrganizationScopeVersionId,
  type PermissionCatalogVersionId,
  type PermissionProfileId,
  type PermissionProfileVersionId,
} from '../access-context/types';
import type { CanonicalPermissionId } from '../permissions/catalog';
import {
  AUTHORIZATION_DENIAL_REASONS,
  DATA_SENSITIVITY_CLASSES,
  DISCLOSURE_CLASSIFICATIONS,
  type AuthorizationInput,
  type AuthorizationResult,
} from './types';

const accessContext = {
  accessContextId: 'ctx-opaque' as AccessContextId,
  accessContextRevision: 4 as AccessContextRevision,
  actor: 'Employee',
  fictionalIdentityId: 'identity-opaque' as FictionalIdentityId,
  permissionProfile: {
    permissionCatalogVersionId: 'catalog-version-opaque' as PermissionCatalogVersionId,
    permissionProfileId: 'profile-opaque' as PermissionProfileId,
    permissionProfileVersionId: 'profile-version-opaque' as PermissionProfileVersionId,
  },
  organizationScope: {
    organizationNodeId: 'node-opaque' as OrganizationNodeId,
    organizationScopeVersionId: 'scope-version-opaque' as OrganizationScopeVersionId,
  },
} as const satisfies AccessContextReference;

describe('access-context and authorization type contracts', () => {
  it('defines exactly the five approved canonical actors', () => {
    expect(ACTORS).toEqual(['Employee', 'Manager', 'HR', 'Director', 'Admin']);
    expect(Object.isFrozen(ACTORS)).toBe(true);
    expectTypeOf<Actor>().toEqualTypeOf<
      'Employee' | 'Manager' | 'HR' | 'Director' | 'Admin'
    >();
  });

  it('uses opaque reference contracts without authority shortcut arrays or organization level', () => {
    const input = {
      subject: { accessContext },
      requestedPermission: 'employee.view_self' as CanonicalPermissionId,
      target: {
        organizationNodeId: 'node-opaque' as OrganizationNodeId,
        sensitivity: 'ORDINARY_BUSINESS',
      },
      disclosureClassification: 'NONDISCLOSING_UNAVAILABLE',
    } as const satisfies AuthorizationInput;

    expect(input.subject.accessContext.actor).toBe('Employee');
    expect(input).not.toHaveProperty('organizationLevel');
    expect(input).not.toHaveProperty('permissionIds');
    expect(input.target).not.toHaveProperty('permittedNodeIds');
  });

  it('provides bounded disclosure, sensitivity, and denial vocabularies', () => {
    expect(DISCLOSURE_CLASSIFICATIONS).toEqual([
      'EXPLICIT_PERMISSION_DENIED',
      'NONDISCLOSING_UNAVAILABLE',
    ]);
    expect(DATA_SENSITIVITY_CLASSES).toEqual([
      'TECHNICAL',
      'ORDINARY_BUSINESS',
      'RESTRICTED_PERSONAL',
      'PAYROLL_SENSITIVE',
    ]);
    expect(AUTHORIZATION_DENIAL_REASONS).toContain('PERMISSION_REJECTED');
    expect(AUTHORIZATION_DENIAL_REASONS).toContain('OUT_OF_SCOPE');
  });

  it('discriminates allow and deny results without implementing evaluation', () => {
    const allowed: AuthorizationResult = {
      allowed: true,
      decision: 'ALLOW',
      evaluatedContextRevision: accessContext.accessContextRevision,
    };
    const denied: AuthorizationResult = {
      allowed: false,
      decision: 'DENY',
      denialReason: 'SENSITIVITY_RESTRICTED',
      disclosureClassification: 'NONDISCLOSING_UNAVAILABLE',
      evaluatedContextRevision: accessContext.accessContextRevision,
    };

    expect(allowed.decision).toBe('ALLOW');
    expect(denied.decision).toBe('DENY');
    expect(denied.disclosureClassification).toBe('NONDISCLOSING_UNAVAILABLE');
  });
});
