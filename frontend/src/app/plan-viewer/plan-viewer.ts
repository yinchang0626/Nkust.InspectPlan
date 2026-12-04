import * as L from 'leaflet';

/** 比例座標：以圖片左上角為原點，0..1。Leaflet 的 lat/lng 不會離開這個檔案。 */
export interface PlanPosition {
  x: number;
  y: number;
}

export interface ViewerSheet {
  url: string;
  name: string;
  width: number;
  height: number;
}

export interface ViewerPoint extends PlanPosition {
  id: string;
  number: number;
}

export interface PlanViewerCallbacks {
  /** 新增模式下點擊圖面內。 */
  onPlace(position: PlanPosition): void;
  onSelect(id: string): void;
  /** 拖曳選取中的點後的新位置。 */
  onMove?(id: string, position: PlanPosition): void;
  onViewChange?(view: { zoom: number; scale: number }): void;
}

export interface PlanViewer {
  setSheet(sheet: ViewerSheet): void;
  setPoints(points: ViewerPoint[], selectedId?: string | null): void;
  setMode(mode: 'pan' | 'add'): void;
  reveal(point: PlanPosition, bottomInset?: number): void;
  fit(): void;
  zoom(delta: number): void;
  destroy(): void;
}

/**
 * 與框架無關的平面圖檢視器（移植自舊專案 tests/plan-workbench/src/plan-viewer.js）。
 * 用 Leaflet 的 CRS.Simple 把圖片當成地圖，標記點依 id 增量更新，平移縮放不重建標記。
 */
export function mountPlanViewer(element: HTMLElement, callbacks: PlanViewerCallbacks): PlanViewer {
  const map = L.map(element, {
    crs: L.CRS.Simple,
    minZoom: -6,
    maxZoom: 3,
    zoomSnap: 0,
    zoomDelta: 0.5,
    zoomControl: false,
    attributionControl: false,
    doubleClickZoom: false,
  });
  const markers = new Map<string, L.Marker>();
  let sheet: ViewerSheet | undefined;
  let overlay: L.ImageOverlay | undefined;
  let bounds: L.LatLngBounds | undefined;
  let adding = false;

  const toLatLng = (p: PlanPosition): L.LatLngExpression => [
    (1 - p.y) * sheet!.height,
    p.x * sheet!.width,
  ];
  const toPosition = (latlng: L.LatLng): PlanPosition => ({
    x: clamp(latlng.lng / sheet!.width),
    y: clamp(1 - latlng.lat / sheet!.height),
  });

  map.on('click', ({ latlng }: L.LeafletMouseEvent) => {
    if (!adding || !sheet || !bounds?.contains(latlng)) return;
    callbacks.onPlace(toPosition(latlng));
  });
  map.on('zoomend moveend', () =>
    callbacks.onViewChange?.({ zoom: map.getZoom(), scale: 2 ** map.getZoom() }),
  );
  const resize = new ResizeObserver(() => map.invalidateSize({ pan: false }));
  resize.observe(element);

  return {
    setSheet(next) {
      sheet = next;
      overlay?.remove();
      for (const marker of markers.values()) marker.remove();
      markers.clear();
      bounds = L.latLngBounds([
        [0, 0],
        [next.height, next.width],
      ]);
      overlay = L.imageOverlay(next.url, bounds, { alt: next.name }).addTo(map);
      map.fitBounds(bounds, { padding: [32, 32], animate: false });
    },
    setPoints(points, selectedId) {
      if (!sheet) return;
      const ids = new Set(points.map((p) => p.id));
      for (const [id, marker] of markers) {
        if (!ids.has(id)) {
          marker.remove();
          markers.delete(id);
        }
      }
      for (const point of points) {
        let marker = markers.get(point.id);
        if (!marker) {
          const label = document.createElement('span');
          marker = L.marker(toLatLng(point), {
            keyboard: true,
            draggable: true,
            icon: L.divIcon({
              className: 'inspection-pin',
              html: label,
              iconSize: [30, 30],
              iconAnchor: [15, 15],
            }),
          });
          const id = point.id;
          marker.on('click', () => callbacks.onSelect(id));
          marker.on('dragend', () => callbacks.onMove?.(id, toPosition(marker!.getLatLng())));
          marker.addTo(map);
          marker.dragging?.disable();
          markers.set(point.id, marker);
        }
        const selected = point.id === selectedId;
        const element = marker.getElement();
        const label = element?.querySelector('span');
        if (label) label.textContent = point.number > 0 ? String(point.number) : '新';
        element?.setAttribute('title', point.number > 0 ? `標記點 ${point.number}` : '新標記點');
        element?.classList.toggle('selected', selected);
        marker.setLatLng(toLatLng(point));
        marker.setZIndexOffset(selected ? 1000 : 0);
        // 只有編輯中的點可以拖曳調整位置。
        if (selected) marker.dragging?.enable();
        else marker.dragging?.disable();
      }
    },
    setMode(mode) {
      adding = mode === 'add';
      element.classList.toggle('placing', adding);
    },
    reveal(point, bottomInset = 0) {
      if (!sheet) return;
      map.invalidateSize({ pan: false });
      map.panInside(toLatLng(point), {
        paddingTopLeft: [35, 35],
        paddingBottomRight: [35, bottomInset + 35],
        animate: false,
      });
    },
    fit() {
      if (bounds) map.fitBounds(bounds, { padding: [32, 32] });
    },
    zoom(delta) {
      map.setZoom(map.getZoom() + delta);
    },
    destroy() {
      resize.disconnect();
      map.remove();
    },
  };
}

function clamp(value: number) {
  return Math.min(1, Math.max(0, value));
}
