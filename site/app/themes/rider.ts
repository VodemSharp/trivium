// Syntax colors sampled from Rider's bundled color schemes:
// Rider Light and Rider Islands Dark (the active Rider 2026.3 scheme).
const sharedScopes = {
    comment: ["comment", "punctuation.definition.comment"],
    keyword: [
        "keyword",
        "keyword.control",
        "keyword.operator.expression",
        "keyword.operator.logical",
        "keyword.operator.new",
        "keyword.operator.word",
        "keyword.type",
        "storage.modifier",
        "storage.type",
    ],
    type: [
        "entity.name.class",
        "entity.name.namespace",
        "entity.name.type",
        "support.class",
        "support.type",
    ],
    method: ["entity.name.function", "meta.function-call.generic", "support.function"],
    string: ["string", "string.quoted", "string.template"],
    interpolation: ["meta.embedded.interpolation", "punctuation.definition.interpolation"],
    number: ["constant.numeric", "constant.language"],
    constant: ["support.constant", "variable.other.constant", "variable.other.enummember"],
    field: ["variable.other.object.property", "variable.other.property", "entity.name.variable.property"],
    operator: [
        "keyword.operator.assignment",
        "keyword.operator.bitwise",
        "keyword.operator.comparison",
        "keyword.operator.logical",
        "keyword.operator.arithmetic",
        "keyword.operator.conditional",
        "keyword.operator.null-conditional",
        "keyword.operator.range",
        "keyword.operator.relational",
        "keyword.operator.arrow",
    ],
    invalid: ["invalid", "invalid.illegal"],
};

export const riderLight = {
    name: "rider-light",
    type: "light" as const,
    colors: {
        "editor.background": "#ffffff",
        "editor.foreground": "#383838",
    },
    settings: [
        {
            settings: {
                foreground: "#383838",
                background: "#ffffff",
            },
        },
        {
            scope: sharedScopes.comment,
            settings: {
                foreground: "#248700",
                fontStyle: "italic",
            },
        },
        {
            scope: sharedScopes.keyword,
            settings: {
                foreground: "#0f54d6",
            },
        },
        {
            scope: sharedScopes.type,
            settings: {
                foreground: "#6b2fba",
            },
        },
        {
            scope: sharedScopes.method,
            settings: {
                foreground: "#00855f",
            },
        },
        {
            scope: sharedScopes.string,
            settings: {
                foreground: "#8c6c41",
            },
        },
        {
            scope: sharedScopes.interpolation,
            settings: {
                foreground: "#8c6c41",
            },
        },
        {
            scope: sharedScopes.number,
            settings: {
                foreground: "#ab2f6b",
            },
        },
        {
            scope: sharedScopes.constant,
            settings: {
                foreground: "#0093a1",
                fontStyle: "bold",
            },
        },
        {
            scope: sharedScopes.field,
            settings: {
                foreground: "#0093a1",
            },
        },
        {
            scope: sharedScopes.operator,
            settings: {
                foreground: "#383838",
            },
        },
        {
            scope: sharedScopes.invalid,
            settings: {
                foreground: "#d91400",
            },
        },
    ],
};

export const riderDark = {
    name: "rider-islands-dark",
    type: "dark" as const,
    colors: {
        "editor.background": "#191a1d",
        "editor.foreground": "#bdbdbd",
    },
    settings: [
        {
            settings: {
                foreground: "#bdbdbd",
                background: "#191a1d",
            },
        },
        {
            scope: sharedScopes.comment,
            settings: {
                foreground: "#85c46c",
                fontStyle: "italic",
            },
        },
        {
            scope: sharedScopes.keyword,
            settings: {
                foreground: "#6c95eb",
            },
        },
        {
            scope: sharedScopes.type,
            settings: {
                foreground: "#c191ff",
            },
        },
        {
            scope: sharedScopes.method,
            settings: {
                foreground: "#39cc9b",
            },
        },
        {
            scope: sharedScopes.string,
            settings: {
                foreground: "#c9a26d",
            },
        },
        {
            scope: sharedScopes.interpolation,
            settings: {
                foreground: "#c9a26d",
            },
        },
        {
            scope: sharedScopes.number,
            settings: {
                foreground: "#ed94c0",
            },
        },
        {
            scope: sharedScopes.constant,
            settings: {
                foreground: "#66c3cc",
                fontStyle: "bold",
            },
        },
        {
            scope: sharedScopes.field,
            settings: {
                foreground: "#66c3cc",
            },
        },
        {
            scope: sharedScopes.operator,
            settings: {
                foreground: "#bdbdbd",
            },
        },
        {
            scope: sharedScopes.invalid,
            settings: {
                foreground: "#ff5647",
            },
        },
    ],
};
