import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { describeError } from '../api/api-error';
import { InspectApi } from '../api/inspect-api';
import { PagedResult, ProjectDto, ProjectInput } from '../api/models';

/** 案件列表：搜尋、分頁、新增，點選進入圖面工作台。 */
@Component({
  selector: 'app-projects-page',
  imports: [FormsModule, RouterLink],
  templateUrl: './projects-page.html',
})
export class ProjectsPage {
  private readonly api = inject(InspectApi);
  private readonly router = inject(Router);

  protected readonly result = signal<PagedResult<ProjectDto> | null>(null);
  protected readonly loading = signal(false);
  protected readonly error = signal('');
  protected search = '';

  protected readonly creating = signal(false);
  protected readonly createError = signal('');
  protected draft: ProjectInput = emptyProject();

  constructor() {
    void this.load(1);
  }

  async load(page: number) {
    this.loading.set(true);
    this.error.set('');
    try {
      this.result.set(await this.api.listProjects(this.search.trim(), page));
    } catch (e) {
      this.error.set(describeError(e));
    } finally {
      this.loading.set(false);
    }
  }

  openCreate() {
    this.draft = emptyProject();
    this.createError.set('');
    this.creating.set(true);
  }

  async create() {
    this.createError.set('');
    try {
      const project = await this.api.createProject({
        ...this.draft,
        address: this.draft.address || null,
        inspectionDate: this.draft.inspectionDate || null,
        remark: this.draft.remark || null,
      });
      this.creating.set(false);
      await this.router.navigate(['/projects', project.id]);
    } catch (e) {
      this.createError.set(describeError(e));
    }
  }
}

function emptyProject(): ProjectInput {
  return { code: '', name: '', address: '', inspectionDate: '', remark: '' };
}
