import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { StudyLessonDto } from '../../core/api/study-models';

/** Mini-cours présenté avant le premier élément nouveau de son thème et de son niveau, avec ses exercices. */
@Component({
  selector: 'app-lesson-step',
  standalone: false,
  templateUrl: './lesson-step.html',
  styleUrl: './lesson-step.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LessonStep {
  readonly lesson = input.required<StudyLessonDto>();
  readonly busy = input(false);
  readonly continue = output<void>();
}
