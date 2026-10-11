export interface KeyMetric {
  label: string;
  value: string | number;
  tone?: 'primary' | 'success' | 'warning' | 'danger' | 'neutral';
}

export interface ReportSection {
  heading: string;
  body: string;
  bullets?: string[];
}

export interface AiReport {
  title: string;
  summary: string;
  keyMetrics: KeyMetric[];
  sections: ReportSection[];
  recommendations: string[];
  generatedAt: string;
}

export interface AiSummary {
  headline: string;
  body: string;
}

export interface ReportTemplate {
  id: string;
  label: string;
  description: string;
  defaultPrompt: string;
}

export interface AiReportProvider {
  moduleId: string;
  moduleLabel: string;
  templates: ReportTemplate[];
  buildContext(): Promise<Record<string, unknown>> | Record<string, unknown>;
}

export interface AiReportRequest {
  moduleId: string;
  prompt: string;
  context: Record<string, unknown>;
  mode: 'report' | 'summary';
  templateLabel?: string | null;
}

export interface AiSummarizeRequest {
  moduleId: string;
  sectionId: string;
  prompt: string;
  context: Record<string, unknown>;
}

export interface AiReportHistoryItem {
  id: string;
  moduleId: string;
  templateLabel: string | null;
  prompt: string;
  reportJson: string;
  generatedAt: string;
}
