<!-- 由 Further.InspectPlan 舊專案文件搬移：apps/Further.InspectPlan.Angular/tests/plan-workbench/README.md（來源 commit d6e92b2，2026-12-04 搬移） -->

> 舊專案平面圖互動原型（Plan Workbench）的說明，系統分析書以它為依據之一。原型程式本身未搬移，可在舊專案 `apps/Further.InspectPlan.Angular/tests/plan-workbench/` 查看。

# InspectPlan Plan Workbench

This is an engineering prototype guide, not the system requirements specification.
See the [Chinese system analysis](../system-analysis.md) for business
requirements, scope, acceptance scenarios and open decisions.

Framework-independent interaction prototype. Run from the Angular workspace:

```sh
npx nx serve plan-workbench
npx nx build plan-workbench
```

Default URL: http://127.0.0.1:4310. Vite selects another port if occupied.
Build output is also served by Storybook at `/plan-workbench/index.html`.

## Question

Can Leaflet image overlays provide comfortable plan navigation with 200 numbered
inspection points, and which editor placement works best on site?
Compare `?variant=sidebar`, `?variant=bottom`, and `?variant=modal`.
The bottom switcher and JSON viewer belong to this demo only.

## Reusable Materials

- `src/plan-viewer.js`: Leaflet adapter with mount, setSheet, setPoints, setMode,
  fit, zoom and destroy. No Angular, ABP, generated contracts or demo fixtures.
- Public point coordinates are normalized x/y from the image's top-left corner.
  The adapter owns the inversion to Leaflet's y/x coordinate system.
- Markers are reconciled by id; panning/zooming does not reconstruct all markers.
- `src/fixtures.js`: deterministic synthetic raster plans in two resolutions and
  sample points. No client documents are embedded.
- `src/main.js` and CSS: editable demo shell, draft/save/cancel behavior, point
  photos, plan switching and HTML record preview. Evaluate before promotion.

An Angular wrapper can mount the adapter after its host element exists, map its
callbacks to outputs, and call destroy on teardown. Keep high-frequency viewport
events outside Angular change detection. The contract mapping awaits Kongming's
first generated contracts; this is not a declaration of backend aggregate types.
Business concepts are provisionally grouped under `s01-basic-data`.

## Exercise

1. Pan, wheel/pinch zoom and fit either built-in plan.
2. Select pin mode, click inside the image, choose several defects, attach photos,
   save. Reopen the point; cancel must discard edits.
3. Switch sheets and return. Load local images of different dimensions.
4. Open the separate 200-point fixture. Pan/zoom and select crowded points.
5. Compare the three editor placements and inspect HTML records or JSON state.

Leaflet 1.9.4 (BSD-2-Clause) is bundled locally, with no map tiles or CDN requests.
See https://leafletjs.com/examples/crs-simple/crs-simple.html and
https://leafletjs.com/reference.html for image bounds and interaction behavior.
Bootstrap Icons reuses the workspace's installed icon package (MIT).

All records and local photo URLs live in memory and disappear on reload. This
does not implement offline storage, synchronization, or device authorization.
The 200-point timing is a local load-to-paint observation, not an FPS guarantee.
Physical tablet pinch behavior still needs a field trial. Moving existing points,
photo annotation, watermarking and PDF export are outside this experiment.

## Verification

2026-09-13: Nx workbench and Storybook builds passed. A local Playwright exercise
passed save/cancel, multiple-sheet isolation, photo attachment retention, point
creation, pan/zoom, 200 markers, HTML records and all three layouts at 1440x1000
and 390x844 without page errors. Screenshots were inspected; mobile editing keeps
the selected point above the panel and save actions visible. This validates the
browser prototype, not physical-device touch performance or a final UX choice.
