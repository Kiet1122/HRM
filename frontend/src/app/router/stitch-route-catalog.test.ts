import { describe, expect, it } from 'vitest';
import inventory from '../../../STITCH_SCREEN_INVENTORY.json';
import { stitchRouteCatalog } from './stitch-route-catalog.generated';

describe('Stitch route coverage', () => {
  it('maps every inventoried destination to an explicit route definition', () => {
    const coveredDestinations = new Set<string>(
      stitchRouteCatalog.flatMap((route) => route.destinationIds),
    );

    expect(coveredDestinations.size).toBe(inventory.destinations.length);
    for (const destination of inventory.destinations) {
      expect(coveredDestinations.has(destination.destinationId)).toBe(true);
    }
  });

  it('uses stable unique route identifiers and actor/path pairs', () => {
    const routeIds = stitchRouteCatalog.map((route) => route.id);
    const actorPaths = stitchRouteCatalog.map((route) => `${route.actor}:${route.path}`);

    expect(new Set(routeIds).size).toBe(routeIds.length);
    expect(new Set(actorPaths).size).toBe(actorPaths.length);
    expect(stitchRouteCatalog.every((route) => route.path.startsWith('/'))).toBe(true);
  });

  it('preserves traceability to every Stitch artifact', () => {
    const inventoriedStitchIds = new Set<string>(
      inventory.artifacts.map((artifact) => artifact.stitchId),
    );
    const routedStitchIds = new Set<string>(
      stitchRouteCatalog.flatMap((route) => route.stitchIds),
    );

    expect(routedStitchIds.size).toBe(inventoriedStitchIds.size);
    for (const stitchId of inventoriedStitchIds) {
      expect(routedStitchIds.has(stitchId)).toBe(true);
    }
  });
});
