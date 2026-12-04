import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  InspectionPointDto,
  InspectionPointInput,
  OptionDto,
  PagedResult,
  PlanSheetCreateInput,
  PlanSheetDto,
  PointPhotoDto,
  PointPhotoInput,
  ProjectDto,
  ProjectInput,
} from './models';

/** 後端 Web API（/api/basic-data/*、/api/inspection/*）。登入沿用網站的 Identity Cookie。 */
@Injectable({ providedIn: 'root' })
export class InspectApi {
  private readonly http = inject(HttpClient);

  // ---- BasicData ----

  listOptions(resource: 'defects' | 'zones', search = '', page = 1) {
    return this.get<PagedResult<OptionDto>>(`/api/basic-data/${resource}`, { search, page });
  }

  /** 選單用：把所有分頁讀完（每頁 20 筆）。 */
  async listAllOptions(resource: 'defects' | 'zones'): Promise<OptionDto[]> {
    const first = await this.listOptions(resource);
    const items = [...first.items];
    for (let page = 2; page <= first.totalPages; page++) {
      items.push(...(await this.listOptions(resource, '', page)).items);
    }
    return items;
  }

  // ---- Projects ----

  listProjects(search = '', page = 1) {
    return this.get<PagedResult<ProjectDto>>('/api/inspection/projects', { search, page });
  }

  getProject(id: string) {
    return this.get<ProjectDto>(`/api/inspection/projects/${id}`);
  }

  createProject(input: ProjectInput) {
    return firstValueFrom(this.http.post<ProjectDto>('/api/inspection/projects', input));
  }

  // ---- Plan sheets ----

  listPlanSheets(projectId: string) {
    return this.get<PlanSheetDto[]>(`/api/inspection/projects/${projectId}/plan-sheets`);
  }

  createPlanSheet(projectId: string, input: PlanSheetCreateInput) {
    return firstValueFrom(
      this.http.post<PlanSheetDto>(`/api/inspection/projects/${projectId}/plan-sheets`, input),
    );
  }

  // ---- Points ----

  listPoints(planSheetId: string) {
    return this.get<InspectionPointDto[]>(`/api/inspection/plan-sheets/${planSheetId}/points`);
  }

  getPoint(id: string) {
    return this.get<InspectionPointDto>(`/api/inspection/points/${id}`);
  }

  createPoint(planSheetId: string, input: InspectionPointInput) {
    return firstValueFrom(
      this.http.post<InspectionPointDto>(
        `/api/inspection/plan-sheets/${planSheetId}/points`,
        input,
      ),
    );
  }

  updatePoint(id: string, input: InspectionPointInput) {
    return firstValueFrom(this.http.put<InspectionPointDto>(`/api/inspection/points/${id}`, input));
  }

  deletePoint(id: string, rowVersion: string | null) {
    return firstValueFrom(
      this.http.delete<void>(`/api/inspection/points/${id}`, {
        params: new HttpParams().set('rowVersion', rowVersion ?? ''),
      }),
    );
  }

  addPhoto(pointId: string, input: PointPhotoInput) {
    return firstValueFrom(
      this.http.post<PointPhotoDto>(`/api/inspection/points/${pointId}/photos`, input),
    );
  }

  removePhoto(pointId: string, photoId: string) {
    return firstValueFrom(
      this.http.delete<void>(`/api/inspection/points/${pointId}/photos/${photoId}`),
    );
  }

  private get<T>(url: string, query?: Record<string, string | number>) {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(query ?? {})) {
      if (value !== '' && value != null) params = params.set(key, value);
    }
    return firstValueFrom(this.http.get<T>(url, { params }));
  }
}
