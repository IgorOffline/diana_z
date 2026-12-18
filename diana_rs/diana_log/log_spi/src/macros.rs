#[macro_export]
macro_rules! error {
    ($($message:tt)+) => {
        $crate::__log($crate::Level::Error, module_path!(), format_args!($($message)+))
    };
}

#[macro_export]
macro_rules! warn {
    ($($message:tt)+) => {
        $crate::__log($crate::Level::Warn, module_path!(), format_args!($($message)+))
    };
}

#[macro_export]
macro_rules! info {
    ($($message:tt)+) => {
        $crate::__log($crate::Level::Info, module_path!(), format_args!($($message)+))
    };
}

#[macro_export]
macro_rules! debug {
    ($($message:tt)+) => {
        $crate::__log($crate::Level::Debug, module_path!(), format_args!($($message)+))
    };
}

#[macro_export]
macro_rules! trace {
    ($($message:tt)+) => {
        $crate::__log($crate::Level::Trace, module_path!(), format_args!($($message)+))
    };
}
