CREATE SCHEMA IF NOT EXISTS app;

CREATE TABLE IF NOT EXISTS app.conversation_states
(
    bot_id bigint NOT NULL,
    user_id bigint NOT NULL,
    chat_id bigint NOT NULL,
    state_key text NOT NULL,
    payload jsonb NOT NULL,
    version bigint NOT NULL,
    created_at timestamptz NOT NULL,
    updated_at timestamptz NOT NULL,
    PRIMARY KEY (bot_id, user_id, chat_id, state_key)
);

CREATE INDEX IF NOT EXISTS ix_conversation_states_updated_at
    ON app.conversation_states (updated_at);
