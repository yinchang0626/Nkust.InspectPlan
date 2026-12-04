import {
  Component,
  DestroyRef,
  ElementRef,
  HostListener,
  afterNextRender,
  computed,
  inject,
  input,
  signal,
  viewChild,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { describeError, isStatus } from '../api/api-error';
import { InspectApi } from '../api/inspect-api';
import {
  InspectionPointDto,
  InspectionPointInput,
  OptionDto,
  PlanSheetDto,
  ProjectDto,
} from '../api/models';
import { PENDING_UPLOAD_PREFIX, assetUrl } from '../core/asset-url';
import { PlanPosition, PlanViewer, mountPlanViewer } from '../plan-viewer/plan-viewer';

/** 編輯中的標記點（新增或修改），按「儲存」才送出 API；取消即丟棄。 */
interface PointDraft {
  /** null 表示尚未建立。 */
  id: string | null;
  number: number;
  x: number;
  y: number;
  zoneId: string | null;
  defectIds: string[];
  note: string;
  photos: DraftPhoto[];
  removedPhotoIds: string[];
  rowVersion: string | null;
}

interface DraftPhoto {
  /** 已登記照片的 id；新加入的照片沒有。 */
  id?: string;
  fileName: string;
  previewUrl: string | null;
  file?: File;
}

interface SamplePlan {
  name: string;
  path: string;
}

const DRAFT_MARKER_ID = '__draft__';

/** 圖面工作台：選平面圖、平移縮放、放置標記點並編輯區域、缺失、備註與照片。 */
@Component({
  selector: 'app-workbench-page',
  imports: [FormsModule, RouterLink],
  templateUrl: './workbench-page.html',
})
export class WorkbenchPage {
  private readonly api = inject(InspectApi);

  /** 路由參數 :id（withComponentInputBinding）。 */
  readonly id = input.required<string>();

  private readonly mapElement = viewChild.required<ElementRef<HTMLElement>>('map');
  private readonly editorElement = viewChild<ElementRef<HTMLElement>>('editor');
  private viewer?: PlanViewer;

  protected readonly project = signal<ProjectDto | null>(null);
  protected readonly sheets = signal<PlanSheetDto[]>([]);
  protected readonly activeSheet = signal<PlanSheetDto | null>(null);
  protected readonly points = signal<InspectionPointDto[]>([]);
  protected readonly zones = signal<OptionDto[]>([]);
  protected readonly defects = signal<OptionDto[]>([]);

  protected readonly mode = signal<'pan' | 'add'>('pan');
  protected readonly zoomText = signal('');
  protected readonly status = signal('');
  protected readonly error = signal('');
  protected readonly busy = signal(false);
  protected readonly draft = signal<PointDraft | null>(null);
  protected readonly editorError = signal('');

  /** 本次瀏覽中加入的照片：照片 id → 瀏覽器內的預覽網址（後端尚未提供上傳）。 */
  private readonly localPhotoUrls = new Map<string, string>();

  protected readonly addingSheet = signal(false);
  protected readonly sheetError = signal('');
  protected sheetDraft = { name: '', imagePath: '' };
  protected readonly samplePlans: SamplePlan[] = [
    { name: '示意平面圖 1F', path: '/sample-plans/house-1f.svg' },
    { name: '示意平面圖 2F', path: '/sample-plans/house-2f.svg' },
  ];

  protected readonly report = signal<
    { sheet: PlanSheetDto; points: InspectionPointDto[] }[] | null
  >(null);

  /** 選單：目前的區域，加上標記點快照中已不存在的區域。 */
  protected readonly zoneOptions = computed(() => {
    const draft = this.draft();
    const list = this.zones().map((z) => ({ id: z.id, label: z.name }));
    const saved = draft?.id ? this.points().find((p) => p.id === draft.id) : undefined;
    if (saved?.zoneId && !list.some((z) => z.id === saved.zoneId)) {
      list.push({ id: saved.zoneId, label: `${saved.zoneName}（已停用）` });
    }
    return list;
  });

  protected readonly defectOptions = computed(() => {
    const draft = this.draft();
    const list = this.defects().map((d) => ({ id: d.id, label: d.name }));
    const saved = draft?.id ? this.points().find((p) => p.id === draft.id) : undefined;
    for (const d of saved?.defects ?? []) {
      if (!list.some((x) => x.id === d.defectId)) {
        list.push({ id: d.defectId, label: `${d.name}（已停用）` });
      }
    }
    return list;
  });

  constructor() {
    afterNextRender(() => {
      this.viewer = mountPlanViewer(this.mapElement().nativeElement, {
        onPlace: (position) => this.startNew(position),
        onSelect: (id) => this.select(id),
        onMove: (id, position) => this.move(id, position),
        onViewChange: ({ scale }) => this.zoomText.set(`${Math.round(scale * 100)}%`),
      });
      void this.load();
    });
    inject(DestroyRef).onDestroy(() => {
      this.viewer?.destroy();
      for (const url of this.localPhotoUrls.values()) URL.revokeObjectURL(url);
      this.releaseDraftPreviews(this.draft());
    });
  }

  // ---------- 載入 ----------

  private async load() {
    this.error.set('');
    try {
      const [project, sheets, zones, defects] = await Promise.all([
        this.api.getProject(this.id()),
        this.api.listPlanSheets(this.id()),
        this.api.listAllOptions('zones'),
        this.api.listAllOptions('defects'),
      ]);
      this.project.set(project);
      this.sheets.set(sheets);
      this.zones.set(zones);
      this.defects.set(defects);
      if (sheets.length) await this.switchSheet(sheets[0].id);
    } catch (e) {
      this.error.set(describeError(e));
    }
  }

  async switchSheet(sheetId: string) {
    const sheet = this.sheets().find((s) => s.id === sheetId);
    if (!sheet) return;
    this.cancel();
    this.activeSheet.set(sheet);
    this.points.set([]);
    this.viewer?.setSheet({
      url: assetUrl(sheet.imagePath) ?? '',
      name: sheet.name,
      width: sheet.imageWidth,
      height: sheet.imageHeight,
    });
    if (!assetUrl(sheet.imagePath)) {
      this.status.set(`圖檔路徑「${sheet.imagePath}」無法在瀏覽器載入`);
    }
    try {
      this.points.set(await this.api.listPoints(sheet.id));
      this.refreshMarkers();
    } catch (e) {
      this.error.set(describeError(e));
    }
  }

  // ---------- 檢視器 ----------

  setMode(mode: 'pan' | 'add') {
    this.mode.set(mode);
    this.viewer?.setMode(mode);
  }

  zoom(delta: number) {
    this.viewer?.zoom(delta);
  }

  fit() {
    this.viewer?.fit();
  }

  private refreshMarkers() {
    const draft = this.draft();
    const draftId = draft ? (draft.id ?? DRAFT_MARKER_ID) : null;
    const markers = this.points()
      .filter((p) => p.id !== draftId)
      .map((p) => ({ id: p.id, number: p.number, x: p.x, y: p.y }));
    if (draft && draftId)
      markers.push({ id: draftId, number: draft.number, x: draft.x, y: draft.y });
    this.viewer?.setPoints(markers, draftId);
  }

  // ---------- 編輯 ----------

  private startNew(position: PlanPosition) {
    if (this.draft() || !this.activeSheet()) return;
    this.edit({
      id: null,
      number: 0, // 編號由系統給定
      ...position,
      zoneId: null,
      defectIds: [],
      note: '',
      photos: [],
      removedPhotoIds: [],
      rowVersion: null,
    });
  }

  private select(id: string) {
    if (this.draft()) return;
    const point = this.points().find((p) => p.id === id);
    if (!point) return;
    this.edit({
      id: point.id,
      number: point.number,
      x: point.x,
      y: point.y,
      zoneId: point.zoneId,
      defectIds: point.defects.map((d) => d.defectId),
      note: point.note ?? '',
      photos: point.photos.map((photo) => ({
        id: photo.id,
        fileName: photo.fileName,
        previewUrl: this.photoUrl(photo.id, photo.storagePath),
      })),
      removedPhotoIds: [],
      rowVersion: point.rowVersion,
    });
  }

  private move(id: string, position: PlanPosition) {
    const draft = this.draft();
    if (!draft || (draft.id ?? DRAFT_MARKER_ID) !== id) return;
    this.draft.set({ ...draft, ...position });
    this.refreshMarkers();
  }

  private edit(draft: PointDraft) {
    this.editorError.set('');
    this.draft.set(draft);
    this.refreshMarkers();
    requestAnimationFrame(() => {
      const inset =
        innerWidth <= 700
          ? (this.editorElement()?.nativeElement.getBoundingClientRect().height ?? 0)
          : 0;
      this.viewer?.reveal(draft, inset);
      this.editorElement()?.nativeElement.querySelector('select')?.focus({ preventScroll: true });
    });
  }

  cancel() {
    this.releaseDraftPreviews(this.draft());
    this.draft.set(null);
    this.editorError.set('');
    this.refreshMarkers();
  }

  patchDraft(patch: Partial<PointDraft>) {
    const draft = this.draft();
    if (draft) this.draft.set({ ...draft, ...patch });
  }

  toggleDefect(defectId: string, checked: boolean) {
    const draft = this.draft();
    if (!draft) return;
    const defectIds = draft.defectIds.filter((id) => id !== defectId);
    if (checked) defectIds.push(defectId);
    this.draft.set({ ...draft, defectIds });
  }

  addPhotos(files: FileList | null) {
    const draft = this.draft();
    if (!draft || !files?.length) return;
    const added = [...files].map((file) => ({
      fileName: file.name,
      previewUrl: URL.createObjectURL(file),
      file,
    }));
    this.draft.set({ ...draft, photos: [...draft.photos, ...added] });
  }

  removePhoto(photo: DraftPhoto) {
    const draft = this.draft();
    if (!draft) return;
    if (photo.file && photo.previewUrl) URL.revokeObjectURL(photo.previewUrl);
    this.draft.set({
      ...draft,
      photos: draft.photos.filter((p) => p !== photo),
      removedPhotoIds: photo.id ? [...draft.removedPhotoIds, photo.id] : draft.removedPhotoIds,
    });
  }

  async save() {
    const draft = this.draft();
    const sheet = this.activeSheet();
    if (!draft || !sheet || this.busy()) return;
    this.busy.set(true);
    this.editorError.set('');
    const input: InspectionPointInput = {
      x: draft.x,
      y: draft.y,
      zoneId: draft.zoneId,
      defectIds: draft.defectIds,
      note: draft.note.trim() || null,
    };
    try {
      const saved = draft.id
        ? await this.api.updatePoint(draft.id, { ...input, rowVersion: draft.rowVersion })
        : await this.api.createPoint(sheet.id, input);
      // 點建立好之後再處理照片；照片的增刪也會更新點的 rowVersion，所以最後重新讀取。
      for (const photoId of draft.removedPhotoIds) {
        await this.api.removePhoto(saved.id, photoId);
      }
      for (const photo of draft.photos.filter((p) => p.file)) {
        const registered = await this.api.addPhoto(saved.id, {
          fileName: photo.fileName,
          storagePath: `${PENDING_UPLOAD_PREFIX}${crypto.randomUUID()}/${photo.fileName}`,
        });
        if (photo.previewUrl) this.localPhotoUrls.set(registered.id, photo.previewUrl);
        photo.file = undefined; // 預覽網址交給 localPhotoUrls 管理
      }
      const fresh = await this.api.getPoint(saved.id);
      this.points.update((list) =>
        [...list.filter((p) => p.id !== fresh.id), fresh].sort((a, b) => a.number - b.number),
      );
      this.status.set(`標記點 ${fresh.number} 已儲存`);
      this.cancel();
    } catch (e) {
      this.editorError.set(describeError(e));
      if (isStatus(e, 409) || isStatus(e, 404)) await this.reloadPoints();
    } finally {
      this.busy.set(false);
    }
  }

  async remove() {
    const draft = this.draft();
    if (!draft?.id || this.busy()) return;
    if (!confirm(`確定刪除標記點 ${draft.number}？`)) return;
    this.busy.set(true);
    try {
      await this.api.deletePoint(draft.id, draft.rowVersion);
      this.points.update((list) => list.filter((p) => p.id !== draft.id));
      this.status.set(`標記點 ${draft.number} 已刪除（編號不會重用）`);
      this.cancel();
    } catch (e) {
      this.editorError.set(describeError(e));
      if (isStatus(e, 409)) await this.reloadPoints();
    } finally {
      this.busy.set(false);
    }
  }

  private async reloadPoints() {
    const sheet = this.activeSheet();
    if (!sheet) return;
    try {
      this.points.set(await this.api.listPoints(sheet.id));
      this.refreshMarkers();
    } catch {
      /* 保留原本的錯誤訊息 */
    }
  }

  private releaseDraftPreviews(draft: PointDraft | null) {
    for (const photo of draft?.photos ?? []) {
      if (photo.file && photo.previewUrl) URL.revokeObjectURL(photo.previewUrl);
    }
  }

  photoUrl(photoId: string, storagePath: string) {
    return this.localPhotoUrls.get(photoId) ?? assetUrl(storagePath);
  }

  zoneName(zoneId: string | null) {
    return this.zoneOptions().find((z) => z.id === zoneId)?.label ?? '';
  }

  // ---------- 平面圖 ----------

  openAddSheet() {
    this.sheetDraft = { name: '', imagePath: '' };
    this.sheetError.set('');
    this.addingSheet.set(true);
  }

  useSample(sample: SamplePlan) {
    this.sheetDraft = { name: this.sheetDraft.name || sample.name, imagePath: sample.path };
  }

  async createSheet() {
    const project = this.project();
    const url = assetUrl(this.sheetDraft.imagePath.trim());
    if (!project) return;
    if (!url) {
      this.sheetError.set('圖檔位置需為網址或以 / 開頭的站台路徑。');
      return;
    }
    this.sheetError.set('');
    try {
      const { width, height } = await measureImage(url);
      const sheet = await this.api.createPlanSheet(project.id, {
        name: this.sheetDraft.name.trim(),
        imagePath: this.sheetDraft.imagePath.trim(),
        imageWidth: width,
        imageHeight: height,
      });
      this.sheets.update((list) => [...list, sheet]);
      this.addingSheet.set(false);
      await this.switchSheet(sheet.id);
    } catch (e) {
      this.sheetError.set(describeError(e));
    }
  }

  // ---------- 紀錄 ----------

  async openReport() {
    try {
      const sections = await Promise.all(
        this.sheets().map(async (sheet) => ({
          sheet,
          points: await this.api.listPoints(sheet.id),
        })),
      );
      this.report.set(sections);
    } catch (e) {
      this.error.set(describeError(e));
    }
  }

  protected readonly assetUrl = assetUrl;

  @HostListener('document:keydown.escape')
  onEscape() {
    if (this.report()) this.report.set(null);
    else if (this.addingSheet()) this.addingSheet.set(false);
    else if (this.draft() && !this.busy()) this.cancel();
  }
}

async function measureImage(url: string): Promise<{ width: number; height: number }> {
  const img = new Image();
  img.src = url;
  try {
    await img.decode();
  } catch {
    throw new Error(`無法載入圖檔：${url}`);
  }
  return { width: img.naturalWidth, height: img.naturalHeight };
}
