-- Table: public.meeting_jobs

-- DROP TABLE IF EXISTS public.meeting_jobs;

CREATE TABLE IF NOT EXISTS public.meeting_jobs
(
    id uuid NOT NULL,
    original_file_name character varying(255) COLLATE pg_catalog."default" NOT NULL,
    stored_file_name character varying(255) COLLATE pg_catalog."default" NOT NULL,
    status character varying(50) COLLATE pg_catalog."default" NOT NULL,
    summary text COLLATE pg_catalog."default",
    error_message text COLLATE pg_catalog."default",
    transcript_path character varying(500) COLLATE pg_catalog."default",
    summary_path character varying(500) COLLATE pg_catalog."default",
    created_at_utc timestamp with time zone NOT NULL,
    started_at_utc timestamp with time zone,
    completed_at_utc timestamp with time zone,
    CONSTRAINT "PK_meeting_jobs" PRIMARY KEY (id)
)

TABLESPACE pg_default;

ALTER TABLE IF EXISTS public.meeting_jobs
    OWNER to postgres;
-- Index: IX_meeting_jobs_status

-- DROP INDEX IF EXISTS public."IX_meeting_jobs_status";

CREATE INDEX IF NOT EXISTS "IX_meeting_jobs_status"
    ON public.meeting_jobs USING btree
    (status COLLATE pg_catalog."default" ASC NULLS LAST)
    TABLESPACE pg_default;